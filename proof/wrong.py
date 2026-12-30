"""Applies one wrong version of the change to both producers, and fails where a line it replaces is not there once."""
import sys

WEB = 'src/eQuantic.UI.Web/WebLoweringVisitor.'
TS = 'src/eQuantic.UI.Runtime/src/shared/lowering/'
VERSIONS = {
    'without': [
        (WEB + 'Interaction.cs', 'var hugs = !fillsWidth && !(_givenItsWidth && Spans(link.Child, child));', 'var hugs = false;'),
        (TS + 'interaction.ts', 'const hugs = !fillsWidth && !(isGivenItsWidth() && spans(node.child as VisualNodeValue, child));',
         'const hugs = false as boolean;'),
    ],
    'always-hugs': [
        (WEB + 'Interaction.cs', 'var hugs = !fillsWidth && !(_givenItsWidth && Spans(link.Child, child));', 'var hugs = !fillsWidth;'),
        (TS + 'interaction.ts', 'const hugs = !fillsWidth && !(isGivenItsWidth() && spans(node.child as VisualNodeValue, child));',
         'const hugs = !fillsWidth;'),
    ],
    'not-handed-on': [
        (WEB + 'cs', '(_givenItsWidth || horizontalAxis is not null) && HandsItsWidthOn(node);',
         '(_givenItsWidth || horizontalAxis is not null) && node is Link;'),
        (TS + 'given-width.ts', '(given.value || horizontalAxis !== null) && handsItsWidthOn(node);',
         "(given.value || horizontalAxis !== null) && node.nodeKind === 'link';"),
    ],
    'component-unread': [
        (WEB + 'Interaction.cs', '        fillsWidth |= child is not null && AnArmFills(child, horizontal: true);\n', ''),
        (TS + 'interaction.ts', "linkFill.width || (child !== null && anArmFills(child, 'width'))", 'linkFill.width'),
    ],
    'stands-anyway': [
        (TS + 'walk.ts', '    was.ambients.givenItsWidth === isGivenItsWidth() &&\n', ''),
    ],
}

for path, right, wrong in VERSIONS[sys.argv[1]]:
    with open(path, encoding='utf-8', newline='') as file:
        text = file.read()
    if text.count(right) != 1:
        sys.exit(f'{path} holds {text.count(right)} of: {right}')
    with open(path, 'w', encoding='utf-8', newline='') as file:
        file.write(text.replace(right, wrong))
