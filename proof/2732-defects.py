# The wrong versions of #2732, each behind EQ_DEFECT, written into the harness of the tree it is given.
import sys
D='System.Environment.GetEnvironmentVariable("EQ_DEFECT")'
def edit(path,pairs):
    p=sys.argv[1]+'/benchmarks/harness/BenchBoard.Harness/'+path; s=open(p,encoding='utf-8').read()
    for a,b in pairs:
        assert s.count(a)==1,(path,s.count(a),a[:80]); s=s.replace(a,b)
    open(p,'w',encoding='utf-8').write(s)
edit('Parity/BenchBoardPage.cs',[
 ('var waiting = calls.Waiting().MinBy(call => call.Since);',f'var waiting = {D} is "main" ? null : calls.Waiting().MinBy(call => call.Since);'),
 ('if (waiting is not null || !now.SequenceEqual(last))',f'if (waiting is not null && {D} is not "limit-alone" || !now.SequenceEqual(last))')])
edit('Measurement/PageCalls.cs',[
 ('.. _circuits.Values.SelectMany(',f'.. _circuits.Values.Where(_ => {D} is not "http-alone").SelectMany('),
 ('                var status = e.GetProperty("response")',f'                if ({D} is "headers-end") _requests.Remove(id);\n                var status = e.GetProperty("response")'),
 ('!e.TryGetProperty("type", out var type) ||',f'{D} is "all-awaited" || !e.TryGetProperty("type", out var type) ||'),
 ('var since = _requests.TryGetValue(id, out var before) ?',f'var since = _requests.TryGetValue(id, out var before) && {D} is not "since-the-last" ?'),
 ('.Where(circuit => !circuit.IsRead)',f'.Where(circuit => !circuit.IsRead && {D} is not "unsaid")'),
])
edit('Measurement/CircuitCalls.cs',[
 ('if (message.IndexOf("OnLocationChanged"u8) < 0) return;',f'if ({D} is "route-unseen" || message.IndexOf("OnLocationChanged"u8) < 0) return;'),
 ('_invocations.Remove(id);\n',f'{{ if ({D} is "any-answer") _invocations.Clear(); _invocations.Remove(id); }}\n'),
 ('if (message.IndexOf("JS.RenderBatch"u8) >= 0) _route = null;',f'if (message.IndexOf("JS.RenderBatch"u8) >= 0) {{ _route = null; if ({D} is "a-render-answers") _invocations.Clear(); }}'),
])
edit('Parity/ParityCheck.cs',[
 ('problem is UnansweredCallException or UnreadableCircuitException)',f'problem is UnansweredCallException || problem is UnreadableCircuitException && {D} is not "circuit-thrown")'),
 ('private static string StillWaiting(PageCalls calls) => calls.Waiting()',f'private static string StillWaiting(PageCalls calls) => {D} is "waiting-unsaid" ? "" : calls.Waiting()'),
 ('stopped.Add(framework.Id);',f'if ({D} is not "as-difference") stopped.Add(framework.Id);'),
 ('log.Step = $"{segment.Name}: {step.Name}";',f'if ({D} is not "step-unsaid") log.Step = $"{{segment.Name}}: {{step.Name}}";'),
])
print('ok')
