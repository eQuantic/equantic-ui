# Puts one mistake at a time into the tree and expects the change's own tests to fail.
import subprocess,os
T=os.environ['EQ_TREE']; V='src/eQuantic.UI.Native.Shell.Android/ViewInWindow.cs'; S='src/eQuantic.UI.Native.Shell.Android/'
M=[('the bars are the window\'s, whatever the view',V,'cover - Math.Max(0, room)','cover'),
('a view past the edge is covered by more than the bar',V,'Math.Max(0, room)','room'),
('a side the view does not reach takes from it',V,'cover <= 0 ? 0 : Math.Max(0, cover - Math.Max(0, room))','cover - Math.Max(0, room)'),
('the top is read from the side',V,'Reached(top, Y)','Reached(top, X)'),
('the bottom forgets where the view starts',V,'WindowHeight - (Y + Height)','WindowHeight - Height'),
('the right forgets where the view starts',V,'WindowWidth - (X + Width)','WindowWidth - Width'),
('the left and the right change places',V,'Reached(left, X)','Reached(right, X)'),
('the answer is in pixels',V,'Reached(top, Y) / scale','Reached(top, Y)'),
('the activity hears the touch again',S+'PhotonActivity.cs','private bool Touched(MotionEvent e)','public override bool OnTouchEvent(MotionEvent? e)'),
('the view hears none',S+'PhotonSurfaceView.cs','public override bool OnTouchEvent(MotionEvent? e)','public bool Heard(MotionEvent? e)'),
('a frame nobody hears keeps what was read',S+'SemanticsSnapshot.cs','            _tree = null;\n            return null;','            return null;'),
('a frame nobody hears walks the screen',S+'SemanticsSnapshot.cs','            _tree = null;\n            return null;','            _tree = semantics();\n            return null;'),
('every question walks the screen',S+'SemanticsSnapshot.cs','_tree ??= semantics()','_tree = semantics()'),
('a frame that is heard says the screen it holds now',S+'SemanticsSnapshot.cs','? null : before;','? null : _tree;'),
('a frame that is heard always says a change',S+'SemanticsSnapshot.cs','return Same(before, _tree) ? null : before;','return before;'),
('a screen that holds nothing is walked at every question',S+'SemanticsSnapshot.cs','_tree ??= semantics()','_tree is { Count: > 0 } ? _tree : _tree = semantics()')]
bad=0
for name,f,a,b in M:
    p=os.path.join(T,f); s=open(p).read(); assert s.count(a)==1,(name,s.count(a))
    open(p,'w').write(s.replace(a,b))
    r=subprocess.run(['dotnet','test','tests/eQuantic.UI.Native.Engine.Tests','--nologo','--filter','FullyQualifiedName~ViewInWindowTests|FullyQualifiedName~TheAndroidViewHears|FullyQualifiedName~SemanticsSnapshot'],cwd=T,capture_output=True,text=True)
    open(p,'w').write(s); out=r.stdout+r.stderr
    how='caught' if 'Failed!' in out else 'DOES NOT BUILD' if 'error CS' in out else 'MISSED'
    bad+=how!='caught'; print(how,'|',name,flush=True)
print('mistakes not caught:',bad); raise SystemExit(bad)
