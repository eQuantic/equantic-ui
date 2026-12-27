import { toLower as $eq$text$toLower } from "../../utils/casing";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { mapSet as $eq$mapSet } from "../../utils/overflow";
import { hasNonWhiteSpace as $eq$text$hasNonWhiteSpace, trimStart as $eq$text$trimStart } from "../../utils/white-space";
import { CSharpLanguage } from "./CSharpLanguage";
import { JsonLanguage } from "./JsonLanguage";
import { PlainTextLanguage } from "./PlainTextLanguage";
import { PythonLanguage } from "./PythonLanguage";
import { TypeScriptLanguage } from "./TypeScriptLanguage";
import { XmlLanguage } from "./XmlLanguage";

export class CodeLanguages {
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (CodeLanguages.$slots === null) {
            if (CodeLanguages.$failure !== null) throw CodeLanguages.$failure;
            let $slots: any = CodeLanguages.$slots = {};
            try {
                $slots.cSharp = null;
                $slots.typeScript = null;
                $slots.python = null;
                $slots.json = null;
                $slots.xml = null;
                $slots.plainText = null;
                $slots.known = null;
                $slots.cSharp = new CSharpLanguage();
                $slots.typeScript = new TypeScriptLanguage();
                $slots.python = new PythonLanguage();
                $slots.json = new JsonLanguage();
                $slots.xml = new XmlLanguage();
                $slots.plainText = new PlainTextLanguage();
                $slots.known = $eq$collections$dictionary<string, any>().set('c#', CodeLanguages.cSharp).set('csharp', CodeLanguages.cSharp).set('cs', CodeLanguages.cSharp).set('typescript', CodeLanguages.typeScript).set('ts', CodeLanguages.typeScript).set('javascript', CodeLanguages.typeScript).set('js', CodeLanguages.typeScript).set('tsx', CodeLanguages.typeScript).set('jsx', CodeLanguages.typeScript).set('python', CodeLanguages.python).set('py', CodeLanguages.python).set('json', CodeLanguages.json).set('xml', CodeLanguages.xml).set('csproj', CodeLanguages.xml).set('html', CodeLanguages.xml).set('plist', CodeLanguages.xml).set('text', CodeLanguages.plainText).set('txt', CodeLanguages.plainText).set('plain', CodeLanguages.plainText);
            } catch ($error) {
                CodeLanguages.$slots = null;
                throw CodeLanguages.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Code.CodeLanguages', $error);
            }
        }
        return CodeLanguages.$slots;
    }

    static get cSharp(): any {
        return CodeLanguages.$init().cSharp;
    }

    static set cSharp(value: any) {
        CodeLanguages.$init().cSharp = value;
    }

    static get typeScript(): any {
        return CodeLanguages.$init().typeScript;
    }

    static set typeScript(value: any) {
        CodeLanguages.$init().typeScript = value;
    }

    static get python(): any {
        return CodeLanguages.$init().python;
    }

    static set python(value: any) {
        CodeLanguages.$init().python = value;
    }

    static get json(): any {
        return CodeLanguages.$init().json;
    }

    static set json(value: any) {
        CodeLanguages.$init().json = value;
    }

    static get xml(): any {
        return CodeLanguages.$init().xml;
    }

    static set xml(value: any) {
        CodeLanguages.$init().xml = value;
    }

    static get plainText(): any {
        return CodeLanguages.$init().plainText;
    }

    static set plainText(value: any) {
        CodeLanguages.$init().plainText = value;
    }

    static get known(): any {
        return CodeLanguages.$init().known;
    }

    static set known(value: any) {
        CodeLanguages.$init().known = value;
    }

    static register(name: string, language: any) {
        return $eq$mapSet(CodeLanguages.known, CodeLanguages.keyOf(name), language);
    }

    static for(name: string | null) {
        if ((!$eq$text$hasNonWhiteSpace(name))) return CodeLanguages.plainText;
        let language: any; 
        return (($0, $1) => ($0.has($1) ? ((language = $0.get($1)), true) : ((language = null!), false)))(CodeLanguages.known, CodeLanguages.keyOf(name)) ? language : CodeLanguages.plainText;
    }

    static keyOf(name: string) {
        return $eq$text$toLower($eq$text$trimStart(name, '.'), true);
    }
}

