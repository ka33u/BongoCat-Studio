import AVFoundation
import Foundation

@MainActor
final class SoundSynth {
    static let shared = SoundSynth()

    private let engine = AVAudioEngine()
    private let player = AVAudioPlayerNode()
    private let format: AVAudioFormat

    private var bongoLowBuffer: AVAudioPCMBuffer?
    private var bongoHighBuffer: AVAudioPCMBuffer?
    private var keyThockBuffer: AVAudioPCMBuffer?
    private var switchChimeBuffer: AVAudioPCMBuffer?
    private var isStarted = false

    private init() {
        let sampleRate: Double = 44100
        self.format = AVAudioFormat(standardFormatWithSampleRate: sampleRate, channels: 1)!
        engine.attach(player)
        engine.connect(player, to: engine.mainMixerNode, format: format)
        engine.mainMixerNode.outputVolume = 0.35

        bongoLowBuffer = makeDrumBuffer(baseFreq: 185, pitchDrop: 65, duration: 0.14, sampleRate: sampleRate)
        bongoHighBuffer = makeDrumBuffer(baseFreq: 275, pitchDrop: 85, duration: 0.12, sampleRate: sampleRate)
        keyThockBuffer = makeKeyClickBuffer(duration: 0.045, sampleRate: sampleRate)
        switchChimeBuffer = makeChimeBuffer(duration: 0.24, sampleRate: sampleRate)
    }

    private func ensureRunning() {
        guard !isStarted else { return }
        do {
            try engine.start()
            player.play()
            isStarted = true
        } catch {
            isStarted = false
        }
    }

    func playBongo(isRight: Bool) {
        guard AppSettings.shared.enableSound else { return }
        ensureRunning()
        guard isStarted, let buf = isRight ? bongoHighBuffer : bongoLowBuffer else { return }
        player.scheduleBuffer(buf, at: nil, options: [], completionHandler: nil)
    }

    func playKeyThock() {
        guard AppSettings.shared.enableSound else { return }
        ensureRunning()
        guard isStarted, let buf = keyThockBuffer else { return }
        player.scheduleBuffer(buf, at: nil, options: [], completionHandler: nil)
    }

    func playSwitchChime() {
        guard AppSettings.shared.enableSound else { return }
        ensureRunning()
        guard isStarted, let buf = switchChimeBuffer else { return }
        player.scheduleBuffer(buf, at: nil, options: [], completionHandler: nil)
    }

    private func makeDrumBuffer(baseFreq: Double, pitchDrop: Double, duration: Double, sampleRate: Double) -> AVAudioPCMBuffer? {
        let frameCount = AVAudioFrameCount(duration * sampleRate)
        guard let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: frameCount) else { return nil }
        buffer.frameLength = frameCount
        guard let data = buffer.floatChannelData?[0] else { return nil }

        var phase: Double = 0
        for i in 0..<Int(frameCount) {
            let t = Double(i) / sampleRate
            let env = exp(-t * 24.0)
            let freq = baseFreq + pitchDrop * exp(-t * 48.0)
            phase += 2.0 * Double.pi * freq / sampleRate
            let body = sin(phase) * 0.72 + sin(phase * 1.52) * 0.18
            let slap = (t < 0.008) ? (Double.random(in: -1...1) * 0.22 * (1.0 - t / 0.008)) : 0
            data[i] = Float((body + slap) * env * 0.55)
        }
        return buffer
    }

    private func makeKeyClickBuffer(duration: Double, sampleRate: Double) -> AVAudioPCMBuffer? {
        let frameCount = AVAudioFrameCount(duration * sampleRate)
        guard let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: frameCount) else { return nil }
        buffer.frameLength = frameCount
        guard let data = buffer.floatChannelData?[0] else { return nil }

        for i in 0..<Int(frameCount) {
            let t = Double(i) / sampleRate
            let env = exp(-t * 95.0)
            let thock = sin(2.0 * Double.pi * 420.0 * t) * 0.45 + sin(2.0 * Double.pi * 1250.0 * t) * 0.25
            let click = (t < 0.004) ? Double.random(in: -0.6...0.6) : 0
            data[i] = Float((thock + click) * env * 0.32)
        }
        return buffer
    }

    private func makeChimeBuffer(duration: Double, sampleRate: Double) -> AVAudioPCMBuffer? {
        let frameCount = AVAudioFrameCount(duration * sampleRate)
        guard let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: frameCount) else { return nil }
        buffer.frameLength = frameCount
        guard let data = buffer.floatChannelData?[0] else { return nil }

        for i in 0..<Int(frameCount) {
            let t = Double(i) / sampleRate
            let env = exp(-t * 14.0)
            let f1 = sin(2.0 * Double.pi * 587.33 * t)
            let f2 = (t > 0.06) ? sin(2.0 * Double.pi * 880.0 * (t - 0.06)) * exp(-(t - 0.06) * 14.0) : 0
            data[i] = Float((f1 * env * 0.35 + f2 * 0.35))
        }
        return buffer
    }
}
