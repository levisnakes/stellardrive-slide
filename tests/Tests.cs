using System; using System.Collections.Generic; using System.Linq; using Mono.Cecil; using Slide; using UnityEngine;
int bad = 0; void Check(string name, bool ok) { if (!ok) bad++; Console.WriteLine((ok ? "pass  " : "FAIL  ") + name); }
const float Dt = 0.02f, Crouch = 2f, Sprint = 7.5f; var S = SlideSettings.Default; Vector3 up = new(0, 1, 0), g = new(0, -12.26f, 0), none = default;
Vector3 Ground(double degrees) { double a = degrees * Math.PI / 180; return new Vector3(0, (float)Math.Cos(a), (float)Math.Sin(a)); } // positive runs downhill towards +Z
// Slides along +Z. Returns seconds until it becomes a crouch walk (99 = still going), distance, top and last speed.
(double time, double far, double top, double last) Go(float speed, double slope, float gravity = 12.26f, double limit = 20) {
  var n = Ground(slope); var v = SlideRules.Flat(new Vector3(0, 0, 1), n).normalized * speed; double t = 0, d = 0, top = 0; bool first = true;
  while (t < limit) { if (!SlideRules.Step(ref v, n, new Vector3(0, -gravity, 0), none, first, true, Crouch, Sprint, Dt, S, out _)) return (t, d, top, v.magnitude); first = false; t += Dt; d += v.magnitude * Dt; top = Math.Max(top, v.magnitude); }
  return (99, d, top, v.magnitude); }
var flat = Go(Sprint, 0); Console.WriteLine($"      flat: {flat.time:0.00} s, {flat.far:0.0} m, top {flat.top:0.0} m/s");
Check("a sprint slide on flat ground gets a push to about 10 m/s and lasts about 2.6 s", flat.top > 9.5 && flat.top <= 10 && Math.Abs(flat.time - 2.6) < 0.2);
foreach (int a in new[] { 5, 10, 15, 20, 30, 45 }) { var r = Go(Sprint, a); var u = Go(Sprint, -a); Console.WriteLine($"      {a,2} degrees down: " + (r.time == 99 ? "keeps going" : $"{r.time:0.0} s") + $", {r.top:0.0} m/s at most; up: {u.time:0.00} s"); }
Check("hills of 8 degrees or more speed you up until 20 m/s and never past it", new[] { 8, 10, 15, 20, 30, 45, 60 }.All(a => Go(Sprint, a, limit: 30) is var r && r.time == 99 && r.last > 19.9 && r.top <= 20.001));
foreach (int a in new[] { 5, 8, 10, 15, 20, 30 }) { var r = Go(Sprint, a, limit: 1); Console.WriteLine($"      {a,2} degrees: 10.0 m/s after the push, {r.last:0.0} m/s one second later"); }
Check("a 10 degree hill adds at least 3 m/s in the first second, and steeper adds more", Go(Sprint, 10, limit: 1).last > 13 && Go(Sprint, 15, limit: 1).last > Go(Sprint, 10, limit: 1).last + 1);
Check("a hill does the same on a planet with low gravity, only slower", Go(Sprint, 10, 2f, 30) is var low && low.time == 99 && low.last > 19.9);
Check("gentle slopes make the slide longer", Go(Sprint, 5).time > flat.time * 1.3); Check("uphill stops you sooner, and steeper is sooner still", Go(Sprint, -10).time < flat.time * 0.65 && Go(Sprint, -25).time < Go(Sprint, -10).time);
Check("low gravity still slows you down", Go(Sprint, 0, 2f) is var moon && moon.time < flat.time * 2.5 + 0.1 && moon.time > flat.time); Console.WriteLine($"      low gravity, flat: {Go(Sprint, 0, 2f).time:0.0} s");
var walk = new Vector3(0, 0, 4.2f); Check("crouching while walking is left to the game", !SlideRules.Step(ref walk, up, g, none, true, true, Crouch, Sprint, Dt, S, out _) && walk.z == 4.2f);
var still = none; Check("standing crouched on a hill does not start a slide", !SlideRules.Step(ref still, Ground(40), g, none, false, true, Crouch, Sprint, Dt, S, out _));
var turn = new Vector3(0, 0, 8); for (int i = 0; i < 25; i++) SlideRules.Step(ref turn, up, g, new Vector3(1, 0, 0), false, false, Crouch, Sprint, Dt, S, out _); double turned = Math.Atan2(turn.x, turn.z) * 180 / Math.PI;
Check($"steering bends the slide by {turned:0} degrees in half a second", Math.Abs(turned - 20) < 1);
var back = new Vector3(0, 0, 8); SlideRules.Step(ref back, up, g, new Vector3(0, 0, -1), false, false, Crouch, Sprint, Dt, S, out _); Check("pulling back does not flip you round", back.z > 7 && back.x == 0);
var rng = new System.Random(3); bool sane = true; for (int i = 0; i < 100000; i++) { var n = new Vector3((float)rng.NextDouble() - .5f, 1, (float)rng.NextDouble() - .5f).normalized; var v = new Vector3(rng.Next(-40, 41), rng.Next(-40, 41), rng.Next(-40, 41)); var w = new Vector3(rng.Next(-1, 2), rng.Next(-1, 2), rng.Next(-1, 2)); if (SlideRules.Step(ref v, n, g * (float)rng.NextDouble(), w, rng.Next(2) == 0, rng.Next(2) == 0, Crouch, Sprint, Dt, S, out _)) sane &= !float.IsNaN(v.x + v.y + v.z) && v.magnitude <= 20.01f && Math.Abs(Vector3.Dot(v, n)) < 0.01f; }
Check("100,000 random slides stay on the ground, under top speed, with no broken numbers", sane);
// The game's own air control: pulls level speed towards running speed.
Vector3 Air(Vector3 v, Vector3 wish) => SlideRules.Flat(wish * Sprint - v, up) * (2f * Dt); Vector3 fast = new(0, 6, 14), slow = new(0, 6, 14), fwd = new(0, 0, 1);
for (int i = 0; i < 60; i++) { fast += SlideRules.KeepSpeed(Air(fast, fwd), fast, up, fwd, Sprint); slow += Air(slow, fwd); }
Check($"a jump out of a slide keeps its speed ({fast.z:0.0} m/s after 1.2 s, the game alone gives {slow.z:0.0})", Math.Abs(fast.z - 14) < .01 && slow.z < 9);
var run = new Vector3(0, 0, 7); Check("normal jumps are unchanged, and pulling back still brakes", SlideRules.KeepSpeed(Air(run, fwd), run, up, fwd, Sprint) == Air(run, fwd) && SlideRules.KeepSpeed(Air(fast, -fwd), fast, up, -fwd, Sprint).z < 0);

// A small stand-in for the game's walking step on flat ground, used by both a host and a player.
(Vector3 v, bool crouch) Walk((Vector3 v, bool crouch) s, bool down, uint tick, PushHistory h) { h.Begin(tick); bool start = down && !s.crouch; s.crouch = down; var v = s.v;
  if (s.crouch && SlideRules.Step(ref v, up, g, fwd, start, h.Ready(tick, S.PushCooldown, Dt), Crouch, Sprint, Dt, S, out bool p)) { if (p) h.Add(tick); return (v, true); }
  float a = s.crouch ? 8 : 40, top = s.crouch ? Crouch : Sprint; return (fwd * Math.Min(s.v.magnitude + a * Dt, top), s.crouch); }
{ var h = new PushHistory(); var s = (v: none, crouch: false); double d = 0; int pushes = 0; for (uint t = 1; t <= 3000; t++) { float was = s.v.magnitude; s = Walk(s, t % 10 < 5, t, h); if (s.crouch && s.v.magnitude > was + 1) pushes++; d += s.v.magnitude * Dt; }
  Check($"tapping crouch gives at most one push a second ({pushes} in 60 s) and averages {d / 60:0.0} m/s", pushes <= 60 && d / 60 < 8.3); }
{ // The host is 8 steps behind and sometimes sends a correction. The player goes back and replays, as the game does.
  bool same = true; for (int run2 = 0; run2 < 200; run2++) { var r = new System.Random(run2); var keys = new bool[600]; bool k = false; for (int i = 0; i < 600; i++) { if (r.Next(12) == 0) k = !k; keys[i] = k; }
    var hh = new PushHistory(); var ph = new PushHistory(); var host = new (Vector3 v, bool crouch)[600]; var me = new (Vector3 v, bool crouch)[600];
    for (uint t = 1; t < 600; t++) { me[t] = Walk(me[t - 1], keys[t], t, ph); if (t <= 8) continue; uint q = t - 8; host[q] = Walk(host[q - 1], keys[q], q, hh); same &= (host[q].v - me[q].v).magnitude < 1e-4f;
      if (r.Next(5) == 0) { me[q] = host[q]; for (uint b = q + 1; b <= t; b++) me[b] = Walk(me[b - 1], keys[b], b, ph); } } }
  Check("host and player agree on every step, even while corrections are replayed (200 runs)", same); }

string game = @"C:\Program Files (x86)\Steam\steamapps\common\StellarDrive Demo\", managed = game + @"StellarDrive_Data\Managed\"; var find = new DefaultAssemblyResolver(); find.AddSearchDirectory(managed); find.AddSearchDirectory(game + @"MelonLoader\net35");
var mod = ModuleDefinition.ReadModule(args[0], new ReaderParameters { AssemblyResolver = find }); var missing = new List<string>();
foreach (var r in mod.GetMemberReferences()) { try { if (r is MethodReference m ? m.Resolve() == null : ((FieldReference)r).Resolve() == null) missing.Add(r.FullName); } catch (Exception e) { missing.Add(r.FullName + " " + e.Message); } }
missing.RemoveAll(x => x.Contains("[") && x.Contains("System.")); missing.ForEach(x => Console.WriteLine("   " + x)); Check("every game call exists in the installed game", missing.Count == 0);
var players = ModuleDefinition.ReadModule(managed + "Players.dll"); var walkType = players.GetType("Players.Physics.PlayerWalkingPhysics");
foreach (var hook in mod.GetTypes().Where(t => t.CustomAttributes.Any(a => a.AttributeType.Name == "HarmonyPatch"))) {
  var at = hook.CustomAttributes.First(a => a.AttributeType.Name == "HarmonyPatch").ConstructorArguments; var target = players.GetType(((TypeReference)at[0].Value).FullName); var methods = target.Methods.Where(m => m.Name == (string)at[1].Value).ToList(); bool ok = methods.Count == 1;
  foreach (var p in hook.Methods.Where(m => m.Name is "Prefix" or "Postfix").SelectMany(m => m.Parameters)) ok &= p.Name is "__instance" or "__state" ? true : p.Name == "__result" ? methods[0].ReturnType.FullName == p.ParameterType.GetElementType().FullName : p.Name.StartsWith("___") ? target.Fields.Any(f => f.Name == p.Name[3..] && f.FieldType.FullName == p.ParameterType.FullName) : methods[0].Parameters.Any(q => q.Name == p.Name && q.ParameterType.GetElementType().FullName == p.ParameterType.GetElementType().FullName);
  Check($"hook on {target.Name}.{at[1].Value} fits the installed game", ok); }
Check("jump hook fits", walkType.Methods.Count(m => m.Name == "ProcessJump" && m.Parameters.Count == 2 && m.Parameters[0].ParameterType.IsByReference) == 1);
var tracked = players.GetTypes().Single(t => t.Name == "TrackedPlayer"); Check("host player lookup fits", tracked.Properties.Any(f => f.Name == "NetworkState"));
Console.WriteLine(bad == 0 ? "ALL PASS" : bad + " FAILED"); return bad;
