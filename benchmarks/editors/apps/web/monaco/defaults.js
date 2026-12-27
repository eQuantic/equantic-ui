// Monaco as it ships: every feature, and nothing turned off.
import 'monaco-editor/features/register.all';
import 'monaco-editor/languages/definitions/python/register';
import { open } from './editor.js';

open({});
