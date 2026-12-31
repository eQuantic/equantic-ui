import { $eq } from "../runtime-exports";
import { CLanguage } from "./CLanguage";
import { CppLanguage } from "./CppLanguage";
import { CSharpLanguage } from "./CSharpLanguage";
import { CssLanguage } from "./CssLanguage";
import { GoLanguage } from "./GoLanguage";
import { HtmlLanguage } from "./HtmlLanguage";
import { JavaLanguage } from "./JavaLanguage";
import { JsonLanguage } from "./JsonLanguage";
import { KotlinLanguage } from "./KotlinLanguage";
import { MarkdownLanguage } from "./MarkdownLanguage";
import { PhpLanguage } from "./PhpLanguage";
import { PlainTextLanguage } from "./PlainTextLanguage";
import { PythonLanguage } from "./PythonLanguage";
import { RustLanguage } from "./RustLanguage";
import { SwiftLanguage } from "./SwiftLanguage";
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
                $slots.java = null;
                $slots.kotlin = null;
                $slots.go = null;
                $slots.rust = null;
                $slots.c = null;
                $slots.cpp = null;
                $slots.swift = null;
                $slots.php = null;
                $slots.python = null;
                $slots.json = null;
                $slots.xml = null;
                $slots.html = null;
                $slots.css = null;
                $slots.markdown = null;
                $slots.plainText = null;
                $slots.known = null;
                $slots.cSharp = new CSharpLanguage();
                $slots.typeScript = new TypeScriptLanguage();
                $slots.java = new JavaLanguage();
                $slots.kotlin = new KotlinLanguage();
                $slots.go = new GoLanguage();
                $slots.rust = new RustLanguage();
                $slots.c = new CLanguage();
                $slots.cpp = new CppLanguage();
                $slots.swift = new SwiftLanguage();
                $slots.php = new PhpLanguage();
                $slots.python = new PythonLanguage();
                $slots.json = new JsonLanguage();
                $slots.xml = new XmlLanguage();
                $slots.html = new HtmlLanguage();
                $slots.css = new CssLanguage();
                $slots.markdown = new MarkdownLanguage();
                $slots.plainText = new PlainTextLanguage();
                $slots.known = $eq.collections.dictionary<string, any>().set('c#', CodeLanguages.cSharp).set('csharp', CodeLanguages.cSharp).set('cs', CodeLanguages.cSharp).set('typescript', CodeLanguages.typeScript).set('ts', CodeLanguages.typeScript).set('javascript', CodeLanguages.typeScript).set('js', CodeLanguages.typeScript).set('tsx', CodeLanguages.typeScript).set('jsx', CodeLanguages.typeScript).set('java', CodeLanguages.java).set('kotlin', CodeLanguages.kotlin).set('kt', CodeLanguages.kotlin).set('kts', CodeLanguages.kotlin).set('go', CodeLanguages.go).set('golang', CodeLanguages.go).set('rust', CodeLanguages.rust).set('rs', CodeLanguages.rust).set('c', CodeLanguages.c).set('h', CodeLanguages.c).set('c++', CodeLanguages.cpp).set('cpp', CodeLanguages.cpp).set('cc', CodeLanguages.cpp).set('cxx', CodeLanguages.cpp).set('hpp', CodeLanguages.cpp).set('hh', CodeLanguages.cpp).set('hxx', CodeLanguages.cpp).set('swift', CodeLanguages.swift).set('php', CodeLanguages.php).set('phtml', CodeLanguages.php).set('python', CodeLanguages.python).set('py', CodeLanguages.python).set('json', CodeLanguages.json).set('xml', CodeLanguages.xml).set('csproj', CodeLanguages.xml).set('props', CodeLanguages.xml).set('targets', CodeLanguages.xml).set('plist', CodeLanguages.xml).set('svg', CodeLanguages.xml).set('html', CodeLanguages.html).set('htm', CodeLanguages.html).set('css', CodeLanguages.css).set('markdown', CodeLanguages.markdown).set('md', CodeLanguages.markdown).set('text', CodeLanguages.plainText).set('txt', CodeLanguages.plainText).set('plain', CodeLanguages.plainText);
            } catch ($error) {
                CodeLanguages.$slots = null;
                throw CodeLanguages.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Code.CodeLanguages', $error);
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

    static get java(): any {
        return CodeLanguages.$init().java;
    }

    static set java(value: any) {
        CodeLanguages.$init().java = value;
    }

    static get kotlin(): any {
        return CodeLanguages.$init().kotlin;
    }

    static set kotlin(value: any) {
        CodeLanguages.$init().kotlin = value;
    }

    static get go(): any {
        return CodeLanguages.$init().go;
    }

    static set go(value: any) {
        CodeLanguages.$init().go = value;
    }

    static get rust(): any {
        return CodeLanguages.$init().rust;
    }

    static set rust(value: any) {
        CodeLanguages.$init().rust = value;
    }

    static get c(): any {
        return CodeLanguages.$init().c;
    }

    static set c(value: any) {
        CodeLanguages.$init().c = value;
    }

    static get cpp(): any {
        return CodeLanguages.$init().cpp;
    }

    static set cpp(value: any) {
        CodeLanguages.$init().cpp = value;
    }

    static get swift(): any {
        return CodeLanguages.$init().swift;
    }

    static set swift(value: any) {
        CodeLanguages.$init().swift = value;
    }

    static get php(): any {
        return CodeLanguages.$init().php;
    }

    static set php(value: any) {
        CodeLanguages.$init().php = value;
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

    static get html(): any {
        return CodeLanguages.$init().html;
    }

    static set html(value: any) {
        CodeLanguages.$init().html = value;
    }

    static get css(): any {
        return CodeLanguages.$init().css;
    }

    static set css(value: any) {
        CodeLanguages.$init().css = value;
    }

    static get markdown(): any {
        return CodeLanguages.$init().markdown;
    }

    static set markdown(value: any) {
        CodeLanguages.$init().markdown = value;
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
        return $eq.mapSet(CodeLanguages.known, CodeLanguages.keyOf(name), language);
    }

    static for(name: string | null) {
        if ((!$eq.text.hasNonWhiteSpace(name))) return CodeLanguages.plainText;
        let language: any; 
        return (($0, $1) => ($0.has($1) ? ((language = $0.get($1)), true) : ((language = null!), false)))(CodeLanguages.known, CodeLanguages.keyOf(name)) ? language : CodeLanguages.plainText;
    }

    static keyOf(name: string) {
        return $eq.text.toLower($eq.text.trimStart(name, '.'), true);
    }
}

