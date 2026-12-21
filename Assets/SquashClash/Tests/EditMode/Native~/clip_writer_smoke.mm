// RAL-212, D4: the real clip encoder (Assets/Plugins/iOS/SquashClipWriter.mm) built for macOS and driven as the game drives it. Unity ignores this folder
// (its name ends in ~); ClipPluginTests compiles both files with xcrun clang++ and runs the program. It prints what it checked and returns 0 only if
// everything held. The files it writes are in NSTemporaryDirectory()/SquashClip and it removes them.
#import <AVFoundation/AVFoundation.h>
#import <CoreMedia/CoreMedia.h>
#import <CoreVideo/CoreVideo.h>
#import <Foundation/Foundation.h>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <vector>
#include <unistd.h>

extern "C" int SquashClipBegin(int width, int height, int fps, int bitrate);
extern "C" int SquashClipFree(void);
extern "C" int SquashClipAppend(const uint8_t* bgra, int bytesPerRow, int frame);
extern "C" void SquashClipFinish(void);
extern "C" void SquashClipCancel(void);
extern "C" int SquashClipState(void);
extern "C" int SquashClipError(void);
extern "C" int SquashClipPath(char* buffer, int length);
extern "C" void SquashClipPurge(void);

enum { Writing = 1, Done = 3, Failed = 4, Cancelled = 5 };
static const int W = 1080, H = 1920, Fps = 30, Rate = 8000000;

static int failures = 0;
static void Check(bool ok, const char* what) {
    printf("%s: %s\n", ok ? "ok" : "FAIL", what);
    if (!ok) failures++;
}
static bool WaitFor(bool (^done)(void)) {
    for (int i = 0; i < 5000; i++) {
        if (done()) return true;
        usleep(2000);
    }
    return false;
}
static NSString* Folder() { return [NSTemporaryDirectory() stringByAppendingPathComponent:@"SquashClip"]; }
static NSString* File() { return [Folder() stringByAppendingPathComponent:@"squash-titans.mp4"]; }
static bool Exists(NSString* path) { return [[NSFileManager defaultManager] fileExistsAtPath:path]; }

// Red on the top half, blue on the bottom half: row 0 is the top. BGRA bytes.
static std::vector<uint8_t> Frame() {
    std::vector<uint8_t> pixels((size_t)W * H * 4);
    for (int y = 0; y < H; y++) {
        for (int x = 0; x < W; x++) {
            uint8_t* p = &pixels[((size_t)y * W + x) * 4];
            bool top = y < H / 2;
            p[0] = top ? 0 : 220;
            p[1] = 0;
            p[2] = top ? 220 : 0;
            p[3] = 255;
        }
    }
    return pixels;
}
static int Write(const std::vector<uint8_t>& frame, int count) {
    int taken = 0;
    for (int k = 0; k < count; k++) {
        if (!WaitFor(^{ return (bool)(SquashClipFree() > 0 || SquashClipState() != Writing); })) break;
        if (!SquashClipAppend(frame.data(), W * 4, k)) break;
        taken++;
    }
    return taken;
}

static void Inspect(NSString* path) {
    AVURLAsset* asset = [AVURLAsset URLAssetWithURL:[NSURL fileURLWithPath:path] options:nil];
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
    AVAssetTrack* track = [asset tracksWithMediaType:AVMediaTypeVideo].firstObject;
    Check(track != nil, "the file has a video track");
    if (track == nil) return;
    Check([asset tracksWithMediaType:AVMediaTypeAudio].count == 0, "no audio track");
    CGSize size = track.naturalSize;
    Check(size.width == W && size.height == H, "1080x1920");
    double seconds = CMTimeGetSeconds(asset.duration);
    printf("   duration %.4f s, %.3f fps\n", seconds, track.nominalFrameRate);
    Check(seconds > 2.99 && seconds < 3.01, "3.00 s");
    Check(track.nominalFrameRate > 29.9 && track.nominalFrameRate < 30.1, "30 fps");
    CMFormatDescriptionRef format = (__bridge CMFormatDescriptionRef)track.formatDescriptions.firstObject;
    Check(format != NULL && CMFormatDescriptionGetMediaSubType(format) == kCMVideoCodecType_H264, "H.264");
    NSString* matrix = (__bridge NSString*)CMFormatDescriptionGetExtension(format, kCMFormatDescriptionExtension_YCbCrMatrix);
    Check([matrix isEqualToString:(__bridge NSString*)kCMFormatDescriptionYCbCrMatrix_ITU_R_709_2], "tagged BT.709");

    NSError* error = nil;
    AVAssetReader* reader = [AVAssetReader assetReaderWithAsset:asset error:&error];
    AVAssetReaderTrackOutput* output = [AVAssetReaderTrackOutput assetReaderTrackOutputWithTrack:track
        outputSettings:@{ (NSString*)kCVPixelBufferPixelFormatTypeKey: @(kCVPixelFormatType_32BGRA) }];
    [reader addOutput:output];
#pragma clang diagnostic pop
    Check([reader startReading], "the file can be read");
    int frames = 0;
    bool topRed = false, bottomBlue = false;
    while (true) {
        CMSampleBufferRef sample = [output copyNextSampleBuffer];
        if (sample == NULL) break;
        CVPixelBufferRef image = CMSampleBufferGetImageBuffer(sample);
        if (image != NULL) {
            if (frames == 0) {
                CVPixelBufferLockBaseAddress(image, kCVPixelBufferLock_ReadOnly);
                const uint8_t* base = (const uint8_t*)CVPixelBufferGetBaseAddress(image);
                size_t stride = CVPixelBufferGetBytesPerRow(image);
                const uint8_t* top = base + stride * 100 + (W / 2) * 4;
                const uint8_t* bottom = base + stride * (H - 100) + (W / 2) * 4;
                printf("   top bgr %d %d %d, bottom bgr %d %d %d\n", top[0], top[1], top[2], bottom[0], bottom[1], bottom[2]);
                topRed = top[2] > 180 && top[0] < 40;
                bottomBlue = bottom[0] > 180 && bottom[2] < 40;
                CVPixelBufferUnlockBaseAddress(image, kCVPixelBufferLock_ReadOnly);
            }
            frames++;
        }
        CFRelease(sample);
    }
    Check(frames == 90, "90 frames");
    Check(topRed && bottomBlue, "row 0 is the top of the picture");
}

int main() {
    @autoreleasepool {
        std::vector<uint8_t> frame = Frame();

        // A whole clip.
        Check(SquashClipBegin(W, H, Fps, Rate) == 1, "begin");
        Check(SquashClipFree() > 0 && SquashClipFree() <= 4, "0 to 4 free slots");
        char path[1024];
        Check(SquashClipPath(path, sizeof path) == 0, "no path before the file is closed");
        Check(Write(frame, 90) == 90, "90 frames taken");
        SquashClipFinish();
        Check(WaitFor(^{ return (bool)(SquashClipState() == Done || SquashClipState() == Failed); }), "finishes");
        Check(SquashClipState() == Done && SquashClipError() == 0, "done without error");
        int length = SquashClipPath(path, sizeof path);
        Check(length > 0, "has a path");
        NSString* written = length > 0 ? [[NSString alloc] initWithBytes:path length:length encoding:NSUTF8StringEncoding] : @"";
        Check([written isEqualToString:File()], "SquashClip/squash-titans.mp4 in the temporary folder");
        Check(Exists(written), "the file exists");
        if (Exists(written)) Inspect(written);
        char tiny[4];
        Check(SquashClipPath(tiny, sizeof tiny) == 0, "a short buffer gives nothing");

        // Cancel deletes the file.
        Check(SquashClipBegin(W, H, Fps, Rate) == 1, "begin again");
        Check(Write(frame, 10) == 10, "10 frames");
        SquashClipCancel();
        Check(SquashClipState() == Cancelled, "cancelled at once");
        Check(WaitFor(^{ return (bool)!Exists(File()); }), "cancel deletes the file");
        Check(SquashClipAppend(frame.data(), W * 4, 10) == 0, "nothing is taken after cancel");

        // A frame out of order.
        Check(SquashClipBegin(W, H, Fps, Rate) == 1, "begin for order");
        Check(SquashClipAppend(frame.data(), W * 4, 1) == 0, "frame 1 first is rejected");
        Check(SquashClipAppend(frame.data(), W * 4, 0) == 1, "frame 0 is taken");
        Check(SquashClipAppend(frame.data(), W * 4, 0) == 0, "a repeated frame is rejected");
        Check(SquashClipState() == Writing, "a rejected frame does not fail the clip");
        SquashClipCancel();

        // Finish without frames.
        Check(SquashClipBegin(W, H, Fps, Rate) == 1, "begin for empty");
        SquashClipFinish();
        Check(WaitFor(^{ return (bool)(SquashClipState() == Done || SquashClipState() == Failed); }), "ends");
        Check(SquashClipState() == Failed && SquashClipError() == 3, "no frames: failed, other");
        Check(WaitFor(^{ return (bool)!Exists(File()); }), "and no file");

        // Cancel while the file is being closed: no file stays, and the next clip is not touched by the earlier one.
        Check(SquashClipBegin(W, H, Fps, Rate) == 1, "begin for cancel while finishing");
        Check(Write(frame, 30) == 30, "30 frames");
        SquashClipFinish();
        SquashClipCancel();
        Check(SquashClipState() == Cancelled, "cancelled while finishing");
        usleep(1500000);
        Check(!Exists(File()), "no file comes back");
        Check(SquashClipState() == Cancelled, "a late completion changes nothing");
        Check(SquashClipBegin(W, H, Fps, Rate) == 1, "begin after it");
        Check(Write(frame, 90) == 90, "90 frames");
        SquashClipFinish();
        Check(WaitFor(^{ return (bool)(SquashClipState() == Done || SquashClipState() == Failed); }), "finishes after a cancelled one");
        Check(SquashClipState() == Done && Exists(File()), "and its file is there");

        // A size the encoder cannot take.
        Check(SquashClipBegin(0, 0, Fps, Rate) == 0 && SquashClipState() == Failed && SquashClipError() == 3, "begin fails cleanly");

        SquashClipPurge();
        Check(WaitFor(^{ return (bool)!Exists(Folder()); }), "purge deletes the folder");
    }
    printf("%s (%d failed)\n", failures == 0 ? "PASS" : "FAIL", failures);
    return failures == 0 ? 0 : 1;
}
