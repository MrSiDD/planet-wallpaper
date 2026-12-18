import AppKit
import CryptoKit

let appVersion = "dev" // build-app.sh puts the release number here

// Wallpapers are drawn at the main screen's pixel size (PLANET_SIZE=1920x1080 overrides it).
let size: (Int, Int) = {
  let wanted = (ProcessInfo.processInfo.environment["PLANET_SIZE"] ?? "").split(separator: "x").compactMap { Int($0) }
  if wanted.count == 2 { return (wanted[0], wanted[1]) }
  if let m = NSScreen.main { return (Int(m.frame.width * m.backingScaleFactor), Int(m.frame.height * m.backingScaleFactor)) }
  return (2560, 1664)
}()
let W = size.0, H = size.1
let unit = min(Double(H) / 1664, Double(W) / 2560) // layout was designed at 2560 x 1664
let cs = CGColorSpace(name: CGColorSpace.sRGB)!
func ctx(_ w: Int, _ h: Int) -> CGContext {
  CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w*4, space: cs, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
}
func compose(_ name: String, _ input: CGImage, crop: Bool) -> Data? {
  var im = input
  if crop && name == "Venus" { im = im.cropping(to: CGRect(x: 0, y: 0, width: Int(Double(im.width)*0.47), height: im.height))! }
  let k = min(1.0, 3000.0 / Double(max(im.width, im.height)))
  let w = Int(Double(im.width)*k), h = Int(Double(im.height)*k)
  let c = ctx(w, h); c.interpolationQuality = .high
  c.draw(im, in: CGRect(x: 0, y: 0, width: w, height: h))
  let p = c.data!.bindMemory(to: UInt8.self, capacity: w*h*4)
  var x0 = w, x1 = 0, y0 = h, y1 = 0
  for y in 0..<h { for x in 0..<w {
    let i = (y*w+x)*4
    let m = max(p[i], p[i+1], p[i+2])
    if name == "Sun" { // fade the corona out in a circle: no square edges, no printed timestamp
      let r = hypot(Double(x) - Double(w)/2, Double(y) - Double(h)/2) / Double(w)
      let f = max(0, min(1, (0.46 - r) / 0.06))
      for j in 0..<3 { p[i+j] = UInt8(Double(p[i+j]) * f) }
    }
    if max(p[i], p[i+1], p[i+2]) < (crop ? 8 : 18) { p[i] = 0; p[i+1] = 0; p[i+2] = 0 }
    else if m > (name == "Titan" ? 8 : 22) { x0 = min(x0,x); x1 = max(x1,x); y0 = min(y0,y); y1 = max(y1,y) }
  }}
  if x1 <= x0 || y1 <= y0 { return nil }
  let body = c.makeImage()!.cropping(to: CGRect(x: x0, y: y0, width: x1-x0+1, height: y1-y0+1))!
  let s = min(1650 * unit / Double(body.width), 1180 * unit / Double(body.height))
  let dw = Double(body.width)*s, dh = Double(body.height)*s
  let o = ctx(W, H); o.interpolationQuality = .high
  o.setFillColor(CGColor(red: 0, green: 0, blue: 0, alpha: 1)); o.fill(CGRect(x: 0, y: 0, width: W, height: H))
  o.draw(body, in: CGRect(x: Double(W)*0.62 - dw/2, y: Double(H)/2 - dh/2, width: dw, height: dh))
  NSGraphicsContext.current = NSGraphicsContext(cgContext: o, flipped: false)
  let label = NSAttributedString(string: name.uppercased(), attributes: [.font: NSFont.systemFont(ofSize: 34 * unit, weight: .light), .foregroundColor: NSColor(white: 1, alpha: 0.6), .kern: 10 * unit])
  label.draw(at: NSPoint(x: Double(W) - 120 * unit - label.size().width, y: 200 * unit))
  return NSBitmapImageRep(cgImage: o.makeImage()!).representation(using: .jpeg, properties: [.compressionFactor: 0.93])
}
func cg(_ data: Data) -> CGImage? { NSBitmapImageRep(data: data)?.cgImage }

let worlds = ["Sun","Mercury","Venus","Earth","Moon","Mars","Jupiter","Saturn","Uranus","Neptune","Pluto","Titan"]
let banned = ["artist","concept","illustration","rendering","simulat","animation","map","diagram","annotat","graphic","montage","compar","collage","poster","transit","eclipse","false","infrared","ultraviolet","radar","topograph","projection","model","globe of","rover","spacecraft","launch","team","engineer","crater","surface","close-up","detail"]

func get(_ url: String) -> Data? {
  guard let u = URL(string: url) else { return nil }
  let done = DispatchSemaphore(value: 0); var result: Data?
  URLSession.shared.dataTask(with: URLRequest(url: u, timeoutInterval: 40)) { d, r, _ in
    if (r as? HTTPURLResponse)?.statusCode == 200 { result = d }; done.signal() }.resume()
  done.wait(); return result
}

// Is this a whole world on a black sky? A full disc fills about 79% of its bounding box.
func wholeWorld(_ name: String, _ im: CGImage) -> Bool {
  let w = 400, h = max(1, 400 * im.height / im.width)
  let c = ctx(w, h); c.draw(im, in: CGRect(x: 0, y: 0, width: w, height: h))
  let p = c.data!.bindMemory(to: UInt8.self, capacity: w*h*4)
  var x0 = w, x1 = 0, y0 = h, y1 = 0, lit = 0, edge = 0, edgeLit = 0
  for y in 0..<h { for x in 0..<w {
    let i = (y*w+x)*4, on = max(p[i], p[i+1], p[i+2]) > 30
    if x < 6 || y < 6 || x >= w-6 || y >= h-6 { edge += 1; if on { edgeLit += 1 } }
    if on { lit += 1; x0 = min(x0,x); x1 = max(x1,x); y0 = min(y0,y); y1 = max(y1,y) }
  }}
  if x1 <= x0 || y1 <= y0 || edgeLit * 100 > edge { return false }
  let bw = Double(x1-x0+1), bh = Double(y1-y0+1), aspect = bw/bh, fill = Double(lit)/(bw*bh)
  if name == "Saturn" { return aspect > 1.6 && aspect < 2.8 && fill > 0.25 && fill < 0.65 && bw > 200 }
  return aspect > 0.93 && aspect < 1.07 && fill > 0.73 && fill < 0.82 && bw > 160
}

// Looks for one unused NASA photo of this world. Returns its id and the finished wallpaper.
func findNew(_ name: String, seen: inout [String]) -> (String, Data)? {
  guard let d = get("https://images-api.nasa.gov/search?q=\(name)&media_type=image&page_size=100"),
    let j = try? JSONSerialization.jsonObject(with: d) as? [String: Any],
    let items = (j["collection"] as? [String: Any])?["items"] as? [[String: Any]] else { return nil }
  var tries = 0
  for item in items.shuffled() {
    guard let info = (item["data"] as? [[String: Any]])?.first, let id = info["nasa_id"] as? String,
      let title = (info["title"] as? String)?.lowercased(), !seen.contains(id) else { continue }
    let words = title.split { !$0.isLetter }.map(String.init)
    if !words.contains(name.lowercased()) || banned.contains(where: title.contains) { continue }
    let about = ((info["description"] as? String) ?? "").lowercased()
    if ["artist", "illustration", "false color", "false-color", "simulat"].contains(where: about.contains) { continue }
    tries += 1; if tries > 25 { break }
    let base = "https://images-assets.nasa.gov/image/\(id)/\(id)".addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed)!
    seen.append(id)
    guard let small = get(base + "~medium.jpg") ?? get(base + "~small.jpg"), let s = cg(small), wholeWorld(name, s),
      let big = get(base + "~orig.jpg") ?? get(base + "~large.jpg"), let b = cg(big),
      max(b.width, b.height) >= 1400, let out = compose(name, b, crop: false) else { continue }
    return (id, out)
  }
  return nil
}

// Shows a random world, changing every 2 hours. All of them appear before any repeats.
let interval: TimeInterval = 2 * 60 * 60
let fm = FileManager.default
let home = URL(fileURLWithPath: CommandLine.arguments[0]).deletingLastPathComponent()
let images = home.appendingPathComponent("images")
let stateFile = home.appendingPathComponent("state.json")

struct State: Codable { var current = ""; var remaining: [String] = []; var changed = Date.distantPast; var fetched: Date? = nil; var seen: [String]? = nil }

func advance(_ s: inout State, _ all: [String]) {
  s.remaining = s.remaining.filter(all.contains)
  if s.remaining.isEmpty {
    s.remaining = all.shuffled()
    // never the same world twice in a row across two rounds
    if s.remaining.count > 1 && s.remaining.last == s.current { s.remaining.swapAt(0, s.remaining.count - 1) }
  }
  s.current = s.remaining.removeLast()
}


// ---- Self-update: once a day the background program looks for a newer GitHub release. ----
func newer(_ a: String, than b: String) -> Bool { a.compare(b, options: .numeric) == .orderedDescending }

// Replaces the program in `home` with the one from the latest release. Returns the new version, or nil if current.
func selfUpdate(_ home: URL) throws -> String? {
  if appVersion == "dev" { return nil } // built from source with install.sh
  let fm = FileManager.default
  guard let answer = get("https://api.github.com/repos/MrSiDD/planet-wallpaper/releases/latest"),
    let release = try JSONSerialization.jsonObject(with: answer) as? [String: Any],
    let tag = release["tag_name"] as? String, let assets = release["assets"] as? [[String: Any]]
  else { throw Problem(errorDescription: "Could not ask GitHub for the latest release.") }
  let version = String(tag.drop(while: { $0 == "v" }))
  if !newer(version, than: appVersion) { return nil }
  guard let asset = assets.first(where: { $0["name"] as? String == "Planet-Wallpaper.zip" }),
    let link = asset["browser_download_url"] as? String, let digest = asset["digest"] as? String,
    let zip = get(link)
  else { throw Problem(errorDescription: "Could not download version \(version).") }
  if digest != "sha256:" + SHA256.hash(data: zip).map({ String(format: "%02x", $0) }).joined() {
    throw Problem(errorDescription: "The download of \(version) is damaged.")
  }
  let tmp = fm.temporaryDirectory.appendingPathComponent("planet-update-" + UUID().uuidString)
  try fm.createDirectory(at: tmp, withIntermediateDirectories: true)
  defer { try? fm.removeItem(at: tmp) }
  let archive = tmp.appendingPathComponent("update.zip")
  try zip.write(to: archive)
  let bundle = tmp.appendingPathComponent("Planet Wallpaper.app")
  if try run("/usr/bin/ditto", ["-x", "-k", archive.path, tmp.path]) != 0
    || run("/usr/bin/codesign", ["--verify", "--strict", bundle.path]) != 0 {
    throw Problem(errorDescription: "Version \(version) did not pass the signature check.")
  }
  // try the new program next to the old one, and only then swap them
  let next = home.appendingPathComponent(programName + ".new")
  defer { try? fm.removeItem(at: next) }
  try? fm.removeItem(at: next)
  try fm.copyItem(at: bundle.appendingPathComponent("Contents/MacOS/PlanetWallpaper"), to: next)
  removexattr(next.path, "com.apple.quarantine", 0)
  if try run("/usr/bin/codesign", ["--force", "--sign", "-", next.path]) != 0 || run(next.path, ["--selftest"]) != 0 {
    throw Problem(errorDescription: "Version \(version) does not run on this Mac.")
  }
  if rename(next.path, home.appendingPathComponent(programName).path) != 0 {
    throw Problem(errorDescription: "Could not replace the program.")
  }
  try version.write(to: home.appendingPathComponent("version"), atomically: true, encoding: .utf8)
  return version
}

// ---- The double-click app. It copies this program to Application Support and runs it from there. ----
let programName = "Planet Wallpaper Switcher" // the name macOS shows for the background task
let appDir = URL(fileURLWithPath: ProcessInfo.processInfo.environment["PLANET_DIR"]
  ?? NSHomeDirectory() + "/Library/Application Support/PlanetWallpaper")
let agentFile = URL(fileURLWithPath: NSHomeDirectory() + "/Library/LaunchAgents/local.planetwallpaper.plist")
let noAgent = ProcessInfo.processInfo.environment["PLANET_NO_AGENT"] != nil
let photos = ["Sun":"PIA26681","Mercury":"PIA15162","Venus":"PIA23791","Earth":"PIA18033","Moon":"PIA00405","Mars":"PIA00407",
  "Jupiter":"PIA02873","Saturn":"PIA11141","Uranus":"PIA18182","Neptune":"PIA01492","Pluto":"PIA19952","Titan":"PIA06230"]

struct Problem: LocalizedError { let errorDescription: String? }

@discardableResult func run(_ tool: String, _ arguments: [String]) throws -> Int32 {
  let p = Process(); p.executableURL = URL(fileURLWithPath: tool); p.arguments = arguments
  try p.run(); p.waitUntilExit(); return p.terminationStatus
}

func copyProgram() throws {
  let target = appDir.appendingPathComponent(programName)
  try FileManager.default.createDirectory(at: appDir, withIntermediateDirectories: true)
  try? FileManager.default.removeItem(at: target)
  try FileManager.default.copyItem(at: Bundle.main.executableURL!, to: target)
  removexattr(target.path, "com.apple.quarantine", 0) // the user has already approved the app
  try run("/usr/bin/codesign", ["--force", "--sign", "-", target.path])
  try appVersion.write(to: appDir.appendingPathComponent("version"), atomically: true, encoding: .utf8)
  try? FileManager.default.removeItem(at: appDir.appendingPathComponent("switcher")) // its name in 1.0
}

func install(_ progress: (String) -> Void) throws {
  let fm = FileManager.default
  let tmp = fm.temporaryDirectory.appendingPathComponent("planets-" + UUID().uuidString)
  try fm.createDirectory(at: tmp, withIntermediateDirectories: true)
  defer { try? fm.removeItem(at: tmp) }
  for (i, (name, id)) in photos.sorted(by: { $0.key < $1.key }).enumerated() {
    progress("Downloading \(name) from NASA (\(i + 1) of \(photos.count))")
    let url = "https://images-assets.nasa.gov/image/\(id)/\(id)~orig.jpg"
    guard let data = get(url) ?? get(url), cg(data) != nil else {
      throw Problem(errorDescription: "Could not download \(name). Check your internet connection and open the app again.")
    }
    try data.write(to: tmp.appendingPathComponent(name + ".jpg"))
  }
  progress("Drawing the wallpapers")
  try copyProgram()
  let program = appDir.appendingPathComponent(programName).path
  if try run(program, ["--build", tmp.path]) != 0 { throw Problem(errorDescription: "Could not draw the wallpapers.") }
  if noAgent { return }
  let store = URL(fileURLWithPath: NSHomeDirectory() + "/Library/Application Support/com.apple.wallpaper/Store/Index.plist")
  try? fm.copyItem(at: store, to: appDir.appendingPathComponent("previous-wallpaper-backup.plist")) // kept from the first install
  try activate()
}

func activate() throws {
  let fm = FileManager.default
  let program = appDir.appendingPathComponent(programName).path
  let log = appDir.appendingPathComponent("log.txt").path
  let agent: [String: Any] = ["Label": "local.planetwallpaper", "ProgramArguments": [program], "RunAtLoad": true,
    "StartInterval": 300, "StandardOutPath": log, "StandardErrorPath": log]
  try fm.createDirectory(at: agentFile.deletingLastPathComponent(), withIntermediateDirectories: true)
  try PropertyListSerialization.data(fromPropertyList: agent, format: .xml, options: 0).write(to: agentFile)
  try run("/bin/launchctl", ["bootout", "gui/\(getuid())/local.planetwallpaper"])
  sleep(1)
  if try run("/bin/launchctl", ["bootstrap", "gui/\(getuid())", agentFile.path]) != 0 {
    throw Problem(errorDescription: "The background task could not be started. Restart your Mac and open the app again.")
  }
}

// An older installation is brought up to this app's version. The pictures and the rotation stay.
func upgradeIfOlder() throws {
  let fm = FileManager.default
  let installed = (try? String(contentsOf: appDir.appendingPathComponent("version"), encoding: .utf8)) ?? "1.1"
  let old = !fm.fileExists(atPath: appDir.appendingPathComponent(programName).path)
  if !old && !(installed == "dev" || newer(appVersion, than: installed)) { return }
  try copyProgram()
  if !noAgent { try activate() }
}

func uninstall() throws {
  let fm = FileManager.default
  if !noAgent {
    try run("/bin/launchctl", ["bootout", "gui/\(getuid())/local.planetwallpaper"])
    try? fm.removeItem(at: agentFile)
  }
  // only delete a folder that really is an installation
  if [programName, "switcher"].contains(where: { fm.fileExists(atPath: appDir.appendingPathComponent($0).path) }) { try fm.removeItem(at: appDir) }
}

func ask(_ title: String, _ text: String, _ buttons: [String]) -> Int {
  let a = NSAlert(); a.messageText = title; a.informativeText = text
  buttons.forEach { a.addButton(withTitle: $0) }
  NSApp.activate(ignoringOtherApps: true)
  return a.runModal().rawValue - NSApplication.ModalResponse.alertFirstButtonReturn.rawValue
}

func installWithWindow() {
  let window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 420, height: 90), styleMask: [.titled], backing: .buffered, defer: false)
  window.title = "Planet Wallpaper"
  let label = NSTextField(labelWithString: "Starting…"); label.frame = NSRect(x: 20, y: 48, width: 380, height: 20)
  let bar = NSProgressIndicator(frame: NSRect(x: 20, y: 18, width: 380, height: 20))
  bar.isIndeterminate = true; bar.startAnimation(nil)
  window.contentView!.addSubview(label); window.contentView!.addSubview(bar); window.center()
  var failure: Error?
  DispatchQueue.global().async {
    do { try install { text in RunLoop.main.perform(inModes: [.common]) { label.stringValue = text } } }
    catch { failure = error }
    RunLoop.main.perform(inModes: [.common]) { NSApp.stopModal() }
  }
  NSApp.activate(ignoringOtherApps: true)
  NSApp.runModal(for: window)
  window.orderOut(nil)
  if let failure { _ = ask("Installation did not finish", failure.localizedDescription, ["OK"]) }
  else { _ = ask("Your planets are installed", "The first one appears in a few seconds, then a new one every 2 hours. Open this app again to skip ahead or uninstall.", ["OK"]) }
}

func runApp() {
  NSApplication.shared.setActivationPolicy(.regular)
  let program = appDir.appendingPathComponent(programName)
  let has = { (name: String) in FileManager.default.fileExists(atPath: appDir.appendingPathComponent(name).path) }
  if !FileManager.default.fileExists(atPath: agentFile.path) || !(has(programName) || has("switcher")) {
    if ask("Install Planet Wallpaper?", "A different world as your wallpaper every 2 hours. It downloads about 25 MB of photos from NASA and runs quietly in the background.", ["Install", "Cancel"]) == 0 {
      installWithWindow()
    }
    return
  }
  do { try upgradeIfOlder() } catch { _ = ask("Could not update", error.localizedDescription, ["OK"]) }
  let installed = (try? String(contentsOf: appDir.appendingPathComponent("version"), encoding: .utf8)) ?? appVersion
  switch ask("Planet Wallpaper is running", "A new world appears every 2 hours. Version \(installed), updated automatically.", ["Next World", "Close", "Uninstall"]) {
  case 0:
    do { try run(program.path, ["--next"]) } catch { _ = ask("Could not change the wallpaper", error.localizedDescription, ["OK"]) }
  case 2:
    if ask("Uninstall Planet Wallpaper?", "This removes the background task and its pictures.", ["Uninstall", "Cancel"]) == 0 {
      do { try uninstall(); _ = ask("Removed", "Pick a new wallpaper in System Settings > Wallpaper. You can now move the app to the Trash.", ["OK"]) }
      catch { _ = ask("Could not uninstall", error.localizedDescription, ["OK"]) }
    }
  default: break
  }
}

if Bundle.main.bundlePath.hasSuffix(".app") {
  // the two flags let a release be tested without clicking through the dialogs
  do {
    if CommandLine.arguments.contains("--app-install") { try install { print($0) } }
    else if CommandLine.arguments.contains("--app-uninstall") { try uninstall() }
    else if CommandLine.arguments.contains("--app-upgrade") { try upgradeIfOlder() }
    else { runApp() }
  } catch { fputs("\(error.localizedDescription)\n", stderr); exit(1) }
  exit(0)
}

let args = CommandLine.arguments
func say(_ s: String) { print("\(Date()): \(s)"); fflush(stdout) }
if args.contains("--update") {
  do { say(try selfUpdate(home).map { "updated to \($0)" } ?? "up to date (\(appVersion))") }
  catch { say(error.localizedDescription); exit(1) }
  exit(0)
}
if args.contains("--build") { // first build from the hand-picked photos in the given folder
  try! fm.createDirectory(at: images, withIntermediateDirectories: true)
  for n in worlds {
    let d = try! Data(contentsOf: URL(fileURLWithPath: "\(args.last!)/\(n).jpg"))
    try! compose(n, cg(d)!, crop: true)!.write(to: images.appendingPathComponent("\(n).jpg"))
  }
  exit(0)
}
if args.contains("--trial") { // writes what the weekly search would accept, without installing it
  var seen: [String] = []
  for n in worlds {
    if let (id, data) = findNew(n, seen: &seen) { try! data.write(to: URL(fileURLWithPath: "\(args.last!)/\(n).jpg")); say("\(n): \(id)") }
    else { say("\(n): nothing passed") }
  }
  exit(0)
}
// "Saturn.jpg" is the original; "Saturn@<id>.jpg" is a newer photo that takes its place.
func files() -> [String] { ((try? fm.contentsOfDirectory(atPath: images.path)) ?? []).filter { $0.hasSuffix(".jpg") } }
func file(_ world: String) -> String { files().first { $0.hasPrefix(world + "@") } ?? world + ".jpg" }
let all = worlds.filter { fm.fileExists(atPath: images.appendingPathComponent(file($0)).path) }
guard !all.isEmpty else { fputs("no images in \(images.path)\n", stderr); exit(1) }

if CommandLine.arguments.contains("--selftest") {
  for _ in 0..<2000 {
    var s = State(), seen: [String] = []
    for _ in 0..<all.count * 3 { advance(&s, all); seen.append(s.current) }
    for r in 0..<3 { precondition(Set(seen[r*all.count..<(r+1)*all.count]).count == all.count, "repeat inside a round") }
    for i in 1..<seen.count { precondition(seen[i] != seen[i-1], "same twice in a row") }
  }
  print("selftest ok, \(all.count) images"); exit(0)
}

var state = (try? JSONDecoder().decode(State.self, from: Data(contentsOf: stateFile))) ?? State()
let age = Date().timeIntervalSince(state.changed)
if CommandLine.arguments.contains("--next") || age >= interval || age < 0 || !all.contains(state.current) {
  advance(&state, all)
  state.changed = Date()
  try! JSONEncoder().encode(state).write(to: stateFile, options: .atomic)
  say(state.current)
}
// Applied on every run, so other desktops and newly plugged-in screens catch up.
let url = images.appendingPathComponent(file(state.current))
var failed = false
for screen in NSScreen.screens where NSWorkspace.shared.desktopImageURL(for: screen)?.path != url.path {
  do {
    try NSWorkspace.shared.setDesktopImageURL(url, for: screen, options: [
      .imageScaling: NSImageScaling.scaleProportionallyUpOrDown.rawValue,
      .allowClipping: false, .fillColor: NSColor.black])
  } catch { fputs("\(error)\n", stderr); failed = true }
}

// Once a week, try to replace one world (not the one on screen) with a new photo.
if state.fetched == nil { state.fetched = Date(); try! JSONEncoder().encode(state).write(to: stateFile, options: .atomic) }
if args.contains("--fetch") || Date().timeIntervalSince(state.fetched!) >= 7 * 24 * 60 * 60 {
  var seen = state.seen ?? ["PIA26681","PIA15162","PIA23791","PIA18033","PIA00405","PIA00407","PIA02873","PIA11141","PIA18182","PIA01492","PIA19952","PIA06230"]
  for n in all.filter({ $0 != state.current }).shuffled() {
    guard let (id, data) = findNew(n, seen: &seen) else { continue }
    let old = files().filter { $0.hasPrefix(n + "@") }
    if (try? data.write(to: images.appendingPathComponent("\(n)@\(id).jpg"), options: .atomic)) != nil {
      for f in old { try? fm.removeItem(at: images.appendingPathComponent(f)) }
      say("new photo for \(n): https://images.nasa.gov/details/\(id)")
    }
    state.fetched = Date()
    break
  }
  state.seen = seen
  try! JSONEncoder().encode(state).write(to: stateFile, options: .atomic)
}
// Once a day, look for a new version. It takes over at the next run.
let checked = home.appendingPathComponent("last-update-check")
let lastCheck = (try? fm.attributesOfItem(atPath: checked.path))?[.modificationDate] as? Date
if lastCheck.map({ Date().timeIntervalSince($0) >= 24 * 60 * 60 }) ?? true {
  fm.createFile(atPath: checked.path, contents: nil)
  do { if let v = try selfUpdate(home) { say("updated to \(v)") } } catch { say(error.localizedDescription) }
}
exit(failed ? 1 : 0)
