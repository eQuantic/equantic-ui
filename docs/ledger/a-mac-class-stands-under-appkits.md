- **2026-12-27 · A class of the Mac's shell stands under AppKit's, for whichever thread asks first**
  ([#2843](https://github.com/eQuantic/equantic-ui/issues/2843),
  [#3109](https://github.com/eQuantic/equantic-ui/issues/3109)): the view's class took its parent from the Objective-C
  runtime without loading AppKit, so a test that asked for it alone made a root class, which answers no message, and spun a
  core for good. It also kept the class before registering it, where a second thread took it with no methods. Both of the
  shell's classes are made by one door now, which loads AppKit, refuses a parent that is not there, and hands the class out
  whole. No app met either: a window loads AppKit first. Proposed and archived through OpenSpec
  (`openspec/specs/native-callbacks`).
