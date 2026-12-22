// RAL-212 (spec 2026-12-21-best-point-vertical-share, section 6.3): writes the vertical clip of the best point as an H.264 MP4 with AVAssetWriter.
// Only AVFoundation, CoreMedia, CoreVideo and Foundation, so the same file is built and tested on a Mac (Tests/EditMode/Native~/clip_writer_smoke.mm).
// The calls come from Unity's thread and never call back: Unity asks for the state. Everything that touches the writer runs on one serial queue.
// The video is silent. The file is NSTemporaryDirectory()/SquashClip/squash-titans.mp4; the free space of the disk is never asked (that would need a
// privacy reason): a full disk is recognised from the writer's error.
#import <AVFoundation/AVFoundation.h>
#import <CoreMedia/CoreMedia.h>
#import <CoreVideo/CoreVideo.h>
#import <Foundation/Foundation.h>
#include <atomic>
#include <cerrno>
#include <cstdint>
#include <cstring>
#include <unistd.h>

#if !__has_feature(objc_arc)
#error SquashClipWriter.mm builds with -fobjc-arc (see its .meta)
#endif

namespace {

enum State { kIdle = 0, kWriting = 1, kFinishing = 2, kDone = 3, kFailed = 4, kCancelled = 5 };
enum Reason { NoError = 0, DiskFull = 1, Interrupted = 2, Other = 3 };
const int Slots = 4; // frames copied and waiting for the writer, at most

std::atomic<int> gState{kIdle}, gReason{NoError}, gPending{0};
// Raised by Begin and Cancel: work queued for an earlier clip sees it and does nothing.
std::atomic<int> gClip{0};

// Touched only on the queue.
AVAssetWriter* gWriter = nil;
AVAssetWriterInput* gInput = nil;
AVAssetWriterInputPixelBufferAdaptor* gAdaptor = nil;
int gWritten = 0;

// Touched only on the caller's thread.
CVPixelBufferPoolRef gPool = NULL;
int gWidth = 0, gHeight = 0, gFps = 0, gNext = 0;

dispatch_queue_t Queue() {
    static dispatch_queue_t queue;
    static dispatch_once_t once;
    dispatch_once(&once, ^{ queue = dispatch_queue_create("squashtitans.clip", DISPATCH_QUEUE_SERIAL); });
    return queue;
}

NSString* Folder() { return [NSTemporaryDirectory() stringByAppendingPathComponent:@"SquashClip"]; }
NSString* File() { return [Folder() stringByAppendingPathComponent:@"squash-titans.mp4"]; }
void DeleteFile() { [[NSFileManager defaultManager] removeItemAtPath:File() error:nil]; }

int ReasonOf(NSError* error) {
    for (NSError* cause = error; cause != nil; cause = cause.userInfo[NSUnderlyingErrorKey]) {
        if ([cause.domain isEqualToString:AVFoundationErrorDomain]) {
            if (cause.code == AVErrorDiskFull) return DiskFull;
            if (cause.code == -11847) return Interrupted; // AVErrorOperationInterrupted: the app left the screen
        }
        if ([cause.domain isEqualToString:NSCocoaErrorDomain] && cause.code == NSFileWriteOutOfSpaceError) return DiskFull;
        if ([cause.domain isEqualToString:NSPOSIXErrorDomain] && cause.code == ENOSPC) return DiskFull;
    }
    return Other;
}

// Queue only: lets the writer go and deletes what it wrote.
void Drop() {
    if (gWriter != nil && gWriter.status == AVAssetWriterStatusWriting) [gWriter cancelWriting];
    gInput = nil;
    gAdaptor = nil;
    gWriter = nil;
    DeleteFile();
}

// Queue only. A cancelled clip stays cancelled.
void Fail(int clip, int reason) {
    if (clip != gClip) return;
    int state = gState.load();
    if (state != kWriting && state != kFinishing) return;
    gReason = reason;
    if (gState.compare_exchange_strong(state, kFailed)) Drop();
}

// Queue only. Appending without the writer's signal would raise, so it is waited for (2 ms at a time, 5 s at most).
void AddFrame(CVPixelBufferRef buffer, CMTime time, int clip) {
    if (clip != gClip || gWriter == nil) return;
    for (int waited = 0; !gInput.readyForMoreMediaData; waited += 2) {
        if (clip != gClip) return;
        if (gWriter.status != AVAssetWriterStatusWriting || waited >= 5000) {
            Fail(clip, ReasonOf(gWriter.error));
            return;
        }
        usleep(2000);
    }
    if (![gAdaptor appendPixelBuffer:buffer withPresentationTime:time]) {
        Fail(clip, ReasonOf(gWriter.error));
        return;
    }
    gWritten++;
}

// Queue only: a writer ready for frames. Returns the error, or nothing (nil) with the writer in place.
NSError* Open(int width, int height, int fps, int bitrate) {
    NSError* error = nil;
    if (![[NSFileManager defaultManager] createDirectoryAtPath:Folder() withIntermediateDirectories:YES attributes:nil error:&error]) return error;
    AVAssetWriter* writer = [AVAssetWriter assetWriterWithURL:[NSURL fileURLWithPath:File()] fileType:AVFileTypeMPEG4 error:&error];
    if (writer == nil) return error;
    writer.shouldOptimizeForNetworkUse = YES;
    // The pixels already carry the screen's gamma (the project renders in Gamma): the file says they are BT.709.
    NSDictionary* settings = @{
        AVVideoCodecKey: AVVideoCodecTypeH264,
        AVVideoWidthKey: @(width),
        AVVideoHeightKey: @(height),
        AVVideoColorPropertiesKey: @{
            AVVideoColorPrimariesKey: AVVideoColorPrimaries_ITU_R_709_2,
            AVVideoTransferFunctionKey: AVVideoTransferFunction_ITU_R_709_2,
            AVVideoYCbCrMatrixKey: AVVideoYCbCrMatrix_ITU_R_709_2
        },
        AVVideoCompressionPropertiesKey: @{
            AVVideoAverageBitRateKey: @(bitrate),
            AVVideoMaxKeyFrameIntervalKey: @(fps),
            AVVideoExpectedSourceFrameRateKey: @(fps),
            AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel
        }
    };
    NSError* refused = [NSError errorWithDomain:AVFoundationErrorDomain code:AVErrorUnknown userInfo:nil];
    if (![writer canApplyOutputSettings:settings forMediaType:AVMediaTypeVideo]) return refused;
    AVAssetWriterInput* input = [AVAssetWriterInput assetWriterInputWithMediaType:AVMediaTypeVideo outputSettings:settings];
    input.expectsMediaDataInRealTime = NO;
    NSDictionary* pixels = @{
        (NSString*)kCVPixelBufferPixelFormatTypeKey: @(kCVPixelFormatType_32BGRA),
        (NSString*)kCVPixelBufferWidthKey: @(width),
        (NSString*)kCVPixelBufferHeightKey: @(height),
        (NSString*)kCVPixelBufferIOSurfacePropertiesKey: @{}
    };
    AVAssetWriterInputPixelBufferAdaptor* adaptor =
        [AVAssetWriterInputPixelBufferAdaptor assetWriterInputPixelBufferAdaptorWithAssetWriterInput:input sourcePixelBufferAttributes:pixels];
    if (![writer canAddInput:input]) return refused;
    [writer addInput:input];
    if (![writer startWriting]) return writer.error ?: refused;
    [writer startSessionAtSourceTime:kCMTimeZero];
    gWriter = writer;
    gInput = input;
    gAdaptor = adaptor;
    return adaptor.pixelBufferPool != NULL ? nil : refused;
}

void ReleasePool() {
    if (gPool == NULL) return;
    CVPixelBufferPoolRelease(gPool);
    gPool = NULL;
}

} // namespace

extern "C" int SquashClipBegin(int width, int height, int fps, int bitrate) {
    @autoreleasepool {
        int clip = ++gClip;
        ReleasePool();
        gState = kIdle;
        gReason = NoError;
        gWidth = width;
        gHeight = height;
        gFps = fps;
        gNext = 0;
        __block int reason = NoError;
        __block CVPixelBufferPoolRef pool = NULL;
        // Waits for the queue: what was queued for an earlier clip sees the new number and only lets its buffer go.
        dispatch_sync(Queue(), ^{
            Drop();
            gPending = 0;
            gWritten = 0;
            if (width <= 0 || height <= 0 || fps <= 0 || bitrate <= 0) {
                reason = Other;
                return;
            }
            NSError* error = Open(width, height, fps, bitrate);
            if (error != nil) {
                reason = ReasonOf(error);
                Drop();
                return;
            }
            pool = CVPixelBufferPoolRetain(gAdaptor.pixelBufferPool);
        });
        if (reason != NoError || clip != gClip) {
            gReason = reason != NoError ? reason : (int)Other;
            gState = kFailed;
            return 0;
        }
        gPool = pool;
        gState = kWriting;
        return 1;
    }
}

extern "C" int SquashClipFree(void) {
    if (gState != kWriting) return 0;
    int free = Slots - gPending.load();
    return free > 0 ? free : 0;
}

// Copies the frame before returning. Rows go from the top down; frames are taken only in order 0, 1, 2...
extern "C" int SquashClipAppend(const uint8_t* bgra, int bytesPerRow, int frame) {
    if (gState != kWriting || bgra == nullptr || gPool == NULL || frame != gNext || gPending >= Slots || bytesPerRow < gWidth * 4) return 0;
    CVPixelBufferRef buffer = NULL;
    if (CVPixelBufferPoolCreatePixelBuffer(kCFAllocatorDefault, gPool, &buffer) != kCVReturnSuccess || buffer == NULL) return 0;
    CVPixelBufferLockBaseAddress(buffer, 0);
    uint8_t* target = static_cast<uint8_t*>(CVPixelBufferGetBaseAddress(buffer));
    size_t stride = CVPixelBufferGetBytesPerRow(buffer);
    for (int y = 0; y < gHeight; y++) memcpy(target + stride * y, bgra + static_cast<size_t>(bytesPerRow) * y, static_cast<size_t>(gWidth) * 4);
    CVPixelBufferUnlockBaseAddress(buffer, 0);
    CVBufferSetAttachment(buffer, kCVImageBufferColorPrimariesKey, kCVImageBufferColorPrimaries_ITU_R_709_2, kCVAttachmentMode_ShouldPropagate);
    CVBufferSetAttachment(buffer, kCVImageBufferTransferFunctionKey, kCVImageBufferTransferFunction_ITU_R_709_2, kCVAttachmentMode_ShouldPropagate);
    CVBufferSetAttachment(buffer, kCVImageBufferYCbCrMatrixKey, kCVImageBufferYCbCrMatrix_ITU_R_709_2, kCVAttachmentMode_ShouldPropagate);

    gPending++;
    gNext++;
    int clip = gClip;
    CMTime time = CMTimeMake(frame, gFps);
    dispatch_async(Queue(), ^{
        @autoreleasepool {
            AddFrame(buffer, time, clip);
        }
        CVPixelBufferRelease(buffer);
        gPending--;
    });
    return 1;
}

extern "C" void SquashClipFinish(void) {
    int expected = kWriting;
    if (!gState.compare_exchange_strong(expected, kFinishing)) return;
    int clip = gClip;
    int fps = gFps;
    dispatch_async(Queue(), ^{
        if (clip != gClip || gWriter == nil) return;
        if (gWritten == 0) {
            Fail(clip, Other);
            return;
        }
        [gInput markAsFinished];
        [gWriter endSessionAtSourceTime:CMTimeMake(gWritten, fps)];
        AVAssetWriter* writer = gWriter;
        [writer finishWritingWithCompletionHandler:^{
            dispatch_async(Queue(), ^{
                if (clip != gClip) return;
                if (writer.status != AVAssetWriterStatusCompleted) {
                    Fail(clip, ReasonOf(writer.error));
                    return;
                }
                gInput = nil;
                gAdaptor = nil;
                gWriter = nil;
                int finishing = kFinishing;
                gState.compare_exchange_strong(finishing, kDone);
            });
        }];
    });
}

// Stops and deletes the file (also a finished one).
extern "C" void SquashClipCancel(void) {
    ++gClip;
    if (gState != kIdle) gState = kCancelled;
    ReleasePool();
    dispatch_async(Queue(), ^{ Drop(); });
}

extern "C" int SquashClipState(void) {
    return gState;
}

extern "C" int SquashClipError(void) {
    return gReason;
}

// Writes the finished file's path (no terminating zero) and returns its length; 0 while there is no finished file or if it does not fit.
extern "C" int SquashClipPath(char* buffer, int length) {
    if (gState != kDone || buffer == nullptr) return 0;
    @autoreleasepool {
        const char* path = File().fileSystemRepresentation;
        size_t count = strlen(path);
        if (length <= 0 || count > static_cast<size_t>(length)) return 0;
        memcpy(buffer, path, count);
        return static_cast<int>(count);
    }
}

extern "C" void SquashClipPurge(void) {
    dispatch_async(Queue(), ^{ [[NSFileManager defaultManager] removeItemAtPath:Folder() error:nil]; });
}
