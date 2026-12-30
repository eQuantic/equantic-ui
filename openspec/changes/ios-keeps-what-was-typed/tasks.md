## 1. The two rules, beside the session both phone shells translate

- [x] 1.1 `TextInputSession.TakesBackWords`: the correction that only takes back what was typed after it
- [x] 1.2 `TextInputSession.WithTyped`: a field's state with what was typed as it was shown

- [x] 1.3 `TextInputSession.Finish`: what the field the caret left holds in the end

## 2. The iOS shell

- [x] 2.1 It refuses that correction
- [x] 2.2 It follows a touch that moved the caret to a field, before the frame
- [x] 2.3 It hands the field the caret left the letters typed before the touch
- [x] 2.4 It reads back what the hidden view holds after a write

## 3. Proof

- [x] 3.1 The rules on the edits an iPhone asked for, and on the ones that stay the keyboard's
- [ ] 3.2 By hand on an iPhone simulator, with the keyboard on the screen, with the change and without it
