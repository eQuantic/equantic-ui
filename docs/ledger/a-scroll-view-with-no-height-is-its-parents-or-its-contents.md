- **2026-12-30 · A scroll view with no height is its parent's or its content's, on both targets.** The web gave a
  `ScrollView` that states no height its parent's wherever it stood, and Photon its content's, so over short content a
  border or a press around it covered another area on each and what followed it in a column stood elsewhere. Both follow
  Flutter's rule now: the size the parent decides, where it decides one, and otherwise the content's, up to the room. On the
  web an item of a line and a layer of a stack hug their content, and the share of a row stops at the row, where a view of a
  long content ran past it and scrolled nothing. On Photon a view between two edges of a stack takes the room between them.
  A lowered node knows whether it stands in a share or in a layer, carried through components and wrappers as the share
  already was, and a component that turns into such a view is still lowered alone. The dashboard's `/view-heights` holds
  twenty-one places over short and tall content to one table, read by chromium, firefox and Photon. A column that counted on the
  view taking what is left writes `Flexible(ScrollView(...))`. A view inside what takes its height from it is still not
  stopped on the web ([#3336](https://github.com/eQuantic/equantic-ui/issues/3336))
  ([#2697](https://github.com/eQuantic/equantic-ui/issues/2697)).
