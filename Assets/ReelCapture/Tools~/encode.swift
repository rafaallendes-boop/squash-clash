import AVFoundation
import AppKit
// Usage: encode <frames-dir> <out.mp4>  (JPEG frames named 0000.jpg..., 60 fps, silent)
let args = CommandLine.arguments
let names = try! FileManager.default.contentsOfDirectory(atPath: args[1]).filter { $0.hasSuffix(".jpg") }.sorted()
let out = URL(fileURLWithPath: args[2]); try? FileManager.default.removeItem(at: out)
let writer = try! AVAssetWriter(outputURL: out, fileType: .mp4)
let input = AVAssetWriterInput(mediaType: .video, outputSettings: [AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: 1080, AVVideoHeightKey: 1920,
  AVVideoColorPropertiesKey: [AVVideoColorPrimariesKey: AVVideoColorPrimaries_ITU_R_709_2, AVVideoTransferFunctionKey: AVVideoTransferFunction_ITU_R_709_2, AVVideoYCbCrMatrixKey: AVVideoYCbCrMatrix_ITU_R_709_2],
  AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: 14_000_000, AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel]])
let adaptor = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: input, sourcePixelBufferAttributes: [kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA, kCVPixelBufferWidthKey as String: 1080, kCVPixelBufferHeightKey as String: 1920])
writer.add(input); precondition(writer.startWriting()); writer.startSession(atSourceTime: .zero)
let info = CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue
for (i, name) in names.enumerated() { autoreleasepool {
  let image = NSImage(contentsOfFile: args[1] + "/" + name)!.cgImage(forProposedRect: nil, context: nil, hints: nil)!
  var buffer: CVPixelBuffer?; CVPixelBufferPoolCreatePixelBuffer(nil, adaptor.pixelBufferPool!, &buffer)
  CVPixelBufferLockBaseAddress(buffer!, [])
  CGContext(data: CVPixelBufferGetBaseAddress(buffer!), width: 1080, height: 1920, bitsPerComponent: 8, bytesPerRow: CVPixelBufferGetBytesPerRow(buffer!), space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: info)!.draw(image, in: CGRect(x: 0, y: 0, width: 1080, height: 1920))
  CVPixelBufferUnlockBaseAddress(buffer!, [])
  while !input.isReadyForMoreMediaData { usleep(1000) }
  precondition(adaptor.append(buffer!, withPresentationTime: CMTime(value: CMTimeValue(i), timescale: 60)))
} }
input.markAsFinished()
let done = DispatchSemaphore(value: 0); writer.finishWriting { done.signal() }; done.wait()
precondition(writer.status == .completed, "\(String(describing: writer.error))")
print(out.path, names.count, "frames")
