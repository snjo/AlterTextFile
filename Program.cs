using AlterTextFile;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using static System.Net.Mime.MediaTypeNames;

Encoding inEncoding = Encoding.UTF8;
Encoding outEncoding = Encoding.UTF8;
bool ByteOrderMark = false;
bool useRegEx = false;
string sourcefile = "";
string? targetfile = null;
RegexOptions regexOptions = RegexOptions.IgnoreCase;
StringComparison stringComparison = StringComparison.OrdinalIgnoreCase;
Write write = new Write();

ConsoleColor White = ConsoleColor.White;
ConsoleColor Black = ConsoleColor.Black;
ConsoleColor Gray = ConsoleColor.Gray;
ConsoleColor DarkGray = ConsoleColor.DarkGray;
ConsoleColor Red = ConsoleColor.Red;
ConsoleColor Yellow = ConsoleColor.Yellow;
ConsoleColor Cyan = ConsoleColor.Cyan;
ConsoleColor Green = ConsoleColor.Green;
ConsoleColor Magenta = ConsoleColor.Magenta;
ConsoleColor Blue = ConsoleColor.Blue;

if (args.Length < 1) // in case the user is starting the program by double clicking, show help text and pause for key press instead of exiting immediately
{
    ShowHelp();
    Console.WriteLine("Press any key to continue");
    Console.ReadKey();
    Environment.Exit(0);
}

if (args[0] == "/?" || args[0].StartsWith("/h")) // extra handling of arguments starting with /, arguments starting with - like -help are handled normally
{
    ShowHelp();
    Environment.Exit(0);
}

//-source file
//-target file
//-samefile
//-regex
//-inencoding
//-outencoding
//-rlblank - removes blank lines
//-rlfirst n - remove n number of lines from start of file
//-rllast n - remove n number of lines from end of file
//-rlcontains "aaa" - remove lines containing string (case insensitive)
//-rlexact "aaa" - remove lines containing an exact match (case insensitive)
//-replace "aaa" "bbb" - replace all instances of a string with
//-contains
//-casesensitive
//-trim
//-verbose
//-help

// Build the arguments list

Dictionary<string, Argument> arguments = [];

for (int i = 0; i < args.Length; i++)
{
    string arg = args[i];
    if (arg.StartsWith("-"))
    {
        Argument newArg = new(arg);
        if (arguments.ContainsKey(arg))
        {
            write.ErrorMessageAndExit($"You can't add the argument {arg} twice");
        }
        arguments.Add(arg, newArg);
        for (int a = i + 1; a <= i + 10; a++)
        {
            if (args.Length > a)
            {
                if (args[a].StartsWith("-") == false)  // \- is an escape character for - in case it's not an actual parameter, gets replaced
                {
                    if (args[a].StartsWith(@"\-"))
                    {
                        args[a] = args[a][1..];
                        //Console.WriteLine($"Escaped \\- to - in line {args[a]}");
                    }
                    newArg.Subargs.Add(args[a]);
                }
                else
                {
                    break;
                }
            }
        }
    }
}

// --- test ---


// Set the argument flags -----------------------------------------------------

if (arguments.ContainsKey("-verbose"))
{
    write.verbose = true;
}

write.VerboseLine("---ARGUMENTS---", DarkGray);
foreach (Argument arg in arguments.Values)
{
    write.VerboseLine($"Name: {arg.Name}", White);
    foreach (string subarg in arg.Subargs)
    {
        write.VerboseLine($"   Subarg: {subarg}", Gray);
    }
}
write.VerboseLine("---------------", DarkGray);

// debug, show a list of all arguments
//if (verbose)
//{
//    foreach (string arg in args)
//    {
//        Console.WriteLine($"ARG : {arg}");
//    }
//}

// Process arguments

if (arguments.ContainsKey("-regex"))
{
    write.VerboseLine(["Regex is ", "ON"], [Gray,Green]);
    useRegEx = true;
}
else
{
    write.VerboseLine(["Regex is ", "OFF"], [Gray, Red]);
}

if (arguments.ContainsKey("-casesensitive"))
{
    write.VerboseLine(["Case sensitivity is ","ON"], [Gray, Green]);
    stringComparison = StringComparison.Ordinal;
    regexOptions = RegexOptions.None;
}
else
{
    write.VerboseLine(["Case sensitivity is ", "OFF"], [Gray, Red]);
}

if (arguments.ContainsKey("-help") || arguments.ContainsKey("-?"))
{
    ShowHelp();
    Environment.Exit(0);
}



// source file -----------------------------------------------------
if (arguments.ContainsKey("-source"))
{
    Argument source = arguments["-source"];
    if (source.Subargs.Count == 0)
    {
        write.ErrorMessageAndExit("Missing filename in -source argument, please specify an input file.");
    }
    sourcefile = source.Subargs[0];
    if (File.Exists(sourcefile))
    {
        write.VerboseLine($"Found file {sourcefile}");
    }
    else
    {
        write.ErrorMessageAndExit($"Source file not found: {sourcefile}");
    }
}
else
{
    write.ErrorMessageAndExit("Missing -source argument, please specify an input file.");
}

// target file -----------------------------------------------------

if (arguments.ContainsKey("-samefile"))
{
    write.VerboseLine("Outputting to the same file as Source");
    targetfile = sourcefile;
}

if (arguments.ContainsKey("-target")) // overrides -samefile for safety if both are specified
{
    Argument target = arguments["-target"];
    if (target.Subargs.Count == 0)
    {
        write.WarningMessage("Missing filename in -source argument, please specify an input file.");
        
    }

    targetfile = target.Subargs[0];
    string? targetDirectory = Path.GetDirectoryName(targetfile);
    if (Directory.Exists(Path.GetDirectoryName(targetfile)))
    {
        write.VerboseLine($"Found directory {targetDirectory}");
    }
    else
    {
        write.WarningMessage($"Target directory not found: {targetDirectory}");
    }
}
else
{
    write.WarningMessage("Missing -target argument, please specify an output file.");
}
if (targetfile == "" || targetfile == null)
{
    write.WarningMessage("Showing processing, but no file is created");
}

// encoding ----------------------------------------------------

if (arguments.ContainsKey("-inencoding"))
{
    Argument arg = arguments["-inencoding"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Too few arguments in -inencoding");
    }
    inEncoding = GetEncoding(arg.Subargs[0]);
}

if (arguments.ContainsKey("-outencoding"))
{
    Argument arg = arguments["-outencoding"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Too few arguments in -outencoding");
    }
    outEncoding = GetEncoding(arg.Subargs[0]);
}

// load file -----------------------------------------------------
string[] linesArray = [];
try
{
    linesArray = File.ReadAllLines(sourcefile, inEncoding);
}
catch (Exception ex)
{
    write.ErrorMessageAndExit($"Error loading source file {sourcefile}\r\n{ex.Message}");
}

Console.WriteLine($"Loaded {linesArray.Length} lines from source file {sourcefile}");
if (linesArray.Length < 1)
{
    write.ErrorMessageAndExit("No lines in source file, exiting");
}

List<string> linesOut = linesArray.ToList();

// fix lines ------------------------------------------------

if (arguments.ContainsKey("-rlfirst"))
{
    Argument arg = arguments["-rlfirst"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Too few arguments in -rlfirst");
    }
    int linecount = 0;
    try
    {
        linecount = int.Parse(arg.Subargs[0]);
    }
    catch (Exception ex)
    {
        write.ErrorMessageAndExit($"Couldn't parse -rlfirst line count {arg.Subargs[0]}\n{ex.Message}");
    }

    int linesOld = linesOut.Count;
    
    linesOut.RemoveRange(0, linecount);
    write.VerboseLine($"Removing first {linecount} lines: {linesOld - linesOut.Count}");
    write.VerboseLine($"First line {linesOut.First()}");
}

if (arguments.ContainsKey("-rllast"))
{
    Argument arg = arguments["-rllast"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Too few arguments in -rllast");
    }
    int linecount = 0;
    try
    {
        linecount = int.Parse(arg.Subargs[0]);
    }
    catch (Exception ex)
    {
        write.ErrorMessageAndExit($"Couldn't parse -rllast line count {arg.Subargs[0]}\r\n{ex.Message}");
    }

    int linesOld = linesOut.Count;
    
    linesOut.RemoveRange(linesOut.Count-linecount, linecount);
    write.VerboseLine($"Removing last {linecount} lines: {linesOld - linesOut.Count}");
    write.VerboseLine($"Last line: {linesOut.Last()}");
}

if (arguments.ContainsKey("-replace"))
{
    Argument arg = arguments["-replace"];
    if (arg.Subargs.Count < 2)
    {
        write.ErrorMessageAndExit("Too few arguments in -replace");
    }

    for (int a = 0; a < arg.Subargs.Count-1; a+=2)
    {
        string oldtext = arg.Subargs[a];
        string newtext = arg.Subargs[a+1];
        write.VerboseLine($"Replace {oldtext} > {newtext}");

        int linesOld = linesOut.Count;
        int linesChanged = 0;
        
        if (useRegEx)
        {
            Regex regex = new Regex(oldtext, regexOptions);
            for (int i = 0; i < linesOut.Count; i++)
            {
                string old = linesOut[i];
                linesOut[i] = Regex.Replace(linesOut[i], oldtext, newtext);
                if (old != linesOut[i])
                {
                    linesChanged++;
                }
            }
        }
        else
        {
            for (int i = 0; i < linesOut.Count; i++)
            {
                string old = linesOut[i];
                linesOut[i] = linesOut[i].Replace(oldtext, newtext, stringComparison);
                if (old != linesOut[i])
                {
                    linesChanged++;
                }
            }
        }
        write.VerboseLine($"Replace Text changed lines {linesChanged}");

    }
}


if (arguments.ContainsKey("-rlcontains"))
{
    Argument arg = arguments["-rlcontains"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Too few arguments in -rlcontains");
    }
    

    //int linesOld = linesOut.Count;
    foreach (string text in arg.Subargs)
    {
        int linesOld = linesOut.Count;
        //string text = arg.Subargs[0];


        if (useRegEx)
        {
            Regex regex = new Regex(text, regexOptions);
            linesOut.RemoveAll(r => regex.IsMatch(r));
        }
        else
        {
            linesOut.RemoveAll(u => u.Contains(text, stringComparison));
        }
        write.VerboseLine($"Removing lines containing '{text}': {linesOld - linesOut.Count}");
    }
}

if (arguments.ContainsKey("-rlexact"))
{
    
    Argument arg = arguments["-rlexact"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Too few arguments in -rlexact");
    }

    Console.WriteLine($"Removing lines with exact match, parameters {arg.Subargs.Count}");
    foreach (string text in arg.Subargs)
    {
        int linesOld = linesOut.Count;
        //string text = arg.Subargs[0];

        if (useRegEx)
        {
            string modifiedregex = text; //\\A{text}\\z
            if ((modifiedregex.StartsWith("\\A") || modifiedregex.StartsWith("^")) == false) { modifiedregex = "\\A" + modifiedregex;}
            if ((modifiedregex.EndsWith("\\Z") || modifiedregex.EndsWith("\\z") || modifiedregex.EndsWith("$")) == false) { modifiedregex = modifiedregex + "\\z"; }
            if (text != modifiedregex) { write.VerboseLine($"regex has been modified from '{text}' to '{modifiedregex}'"); }
            Regex regex = new Regex($"{modifiedregex}", regexOptions);
            linesOut.RemoveAll(r => regex.IsMatch(r));
        }
        else
        {
            linesOut.RemoveAll(u => u.Equals(text, stringComparison));
        }
        write.VerboseLine($"Removing lines matching {text}: {linesOld - linesOut.Count}");
    }
}


if (arguments.ContainsKey("-trim"))
{
    int linesChanged = 0;
    for (int i = 0; i < linesOut.Count; i++)
    {
        int l = linesOut[i].Length;
        linesOut[i] = linesOut[i].Trim();
        if (l != linesOut[i].Length)
        {
            linesChanged++;
        }
    }
    write.VerboseLine($"Trimmed lines: {linesChanged}");
}

if (arguments.ContainsKey("-rlblank"))
{
    int linesOld = linesOut.Count;
    linesOut.RemoveAll(u => u.Trim().Length == 0);
    write.VerboseLine($"Removed empty lines: {linesOld -linesOut.Count}");
}

bool ContainsMustMatchAll = false;
if (arguments.ContainsKey("-matchall"))
{
    ContainsMustMatchAll = true;
}

if (arguments.ContainsKey("-contains"))
{
    Argument arg = arguments["-contains"];
    if (arg.Subargs.Count < 1)
    {
        write.ErrorMessageAndExit("Too few arguments in -contains");
    }
    string argtext = "";
    foreach (string s in arg.Subargs) { argtext += $"'{s}', "; }
    argtext = argtext[..^2];
    write.VerboseLine($"Showing lines containing {argtext}:");
    write.VerboseLine($"");

    List<string> keepLines = [];

    foreach (string line in linesOut)
    {
        int matches = 0;
        foreach (string text in arg.Subargs)
        {
            if (useRegEx)
            {
                Regex regex = new Regex(text, regexOptions);
                if (regex.IsMatch(line))
                {
                    matches++;
                }
            }
            else
            {
                if (line.Contains(text, stringComparison))
                {
                    matches++;
                }
            }
        }
        if ((ContainsMustMatchAll == false && matches > 0) || (ContainsMustMatchAll && matches == arg.Subargs.Count))
        {
            keepLines.Add(line);
            write.VerboseLine(line,Green);
        }
        linesOut = keepLines;
    }
    write.VerboseLine($"");
}

// save file

if (targetfile != null)
{
    Console.WriteLine($"Saving to file {targetfile}");
    try
    {
        if (outEncoding == Encoding.UTF8 && ByteOrderMark == false)
        {
            File.WriteAllLines(targetfile, linesOut.ToArray()); // Don't add Byte order mark (0x EF BB BF) to the start of the file in UTF-8
        }
        else
        {
            File.WriteAllLines(targetfile, linesOut.ToArray(), outEncoding); // set custom encoding, when UTF-8 encoding is specified, byte order mark gets added automatically
        }
    }
    catch (Exception ex)
    {
        write.ErrorMessageAndExit($"Error writing to file {targetfile}\n{ex.Message}");
    }
}


Encoding GetEncoding(string encodingName)
{
    write.VerboseLine("Getting encoding from value:" + encodingName);
    switch (encodingName.ToLowerInvariant())
    {
        case "":
            return Encoding.UTF8;
        case "default":
            return Encoding.Default;
        case "utf-8":
        case "utf8":
            return Encoding.UTF8;
        case "utf-8-bom":
        case "utf8bom":
            ByteOrderMark = true;
            return Encoding.UTF8;
        case "latin1":
            return Encoding.Latin1;
        case "ascii":
            return Encoding.ASCII;
        default:
            try
            {
                write.VerboseLine("Custom encoding detected");
                if (int.TryParse(encodingName, out int value))
                {
                    write.VerboseLine("Encoding, parsing codepage: " + value);
                    write.VerboseLine("Encoding result:" + GetEncodingDOS(value).EncodingName);
                    return GetEncodingDOS(value);
                }
                else
                {
                    write.VerboseLine("Encoding, parsing name: " + encodingName);
                    write.VerboseLine("Encoding result:" + Encoding.GetEncoding(encodingName));
                    return Encoding.GetEncoding(encodingName);
                }
            }
            catch
            {
                write.WarningMessage($"Error parsing encoding {encodingName}, defaulting to UTF-8");
                return Encoding.UTF8; // should be unreachable
            }
    }
}

static Encoding GetEncodingDOS(int codepage)
{
    Encoding encoding;
    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    try
    {
        encoding = Encoding.GetEncoding(codepage);
    }
    catch
    {
        encoding = Encoding.UTF8;
    }
    return encoding;
}

void ShowHelp()
{
    ConsoleColor previousColor = Console.ForegroundColor;
    write.Line();
    Console.WriteLine("Processes a text file to remove unwanted lines or strings, or change codepage");
    Console.Write("By Andreas Aakvik Gogstad, Source code: ");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("https://github.com/snjo/altertextfile");
    Console.ForegroundColor = previousColor;
    Console.WriteLine();
    write.Line(["ALTERTEXTFILE.EXE ","-source ","FILENAME ","-target ","FILENAME ","(other arguments)"], [White,Cyan,Blue,Cyan,Blue,Cyan]);
    Console.WriteLine();
    write.Line(["-source ","FILEPATH        ",    "The file to read from"], [Cyan, Blue, Gray]);
    write.Line(["-target ","FILEPATH        ",    "The file to write to"], [Cyan, Blue, Gray]);
    write.Line(["-samefile               ",       "Input and output to the same file (unless -target is also specified)"], [Cyan, Gray]);
    write.Line(["-regex                  ",       "Use regular expressions to parse -rlcontains, -rlexact, -replace, -contains"], [Cyan, Gray]);
    write.Line(["-inencoding ","CODEPAGE    ",    "Read source file using UTF8/Latin1/865..."], [Cyan, Blue, Gray]);
    write.Line(["-outencoding ","CODEPAGE   ",    "Write to target file using UTF8/Latin1/865..."], [Cyan, Blue, Gray]);
    write.Line(["-rlblank                ",       "Removes blank lines"], [Cyan, Gray]);
    write.Line(["-rlfirst ","n              ",    "Remove n number of lines from start of file"], [Cyan, Blue, Gray]);
    write.Line(["-rllast ","n               ",    "Remove n number of lines from end of file"], [Cyan, Blue, Gray]);
    write.Line(["-rlcontains ","\"aaa\" +     ",  "Remove lines containing string (case insensitive)"], [Cyan, Blue, Gray]);
    write.Line(["-rlexact ","\"aaa\" +        ",  "Remove lines containing an exact match (case insensitive). If using regex, adds \\A...\\z"], [Cyan, Blue, Gray]);
    write.Line(["-casesensitive          ",       "Use strict case matching"], [Cyan, Gray]);
    write.Line(["-replace ","\"aaa\" \"bbb\" ++ ","Replace all instances of a string with (always case sensitive)"], [Cyan, Blue, Gray]);
    write.Line(["-contains               ",       "Removes all lines not matching one of the arguments"], [Cyan, Gray]);
    write.Line(["-matchall               ",       "Must match all of the arguments when using -contains"], [Cyan, Gray]);
    write.Line(["-trim                   ",       "Trim white space at the start and end of lines"], [Cyan, Gray]);
    write.Line(["-verbose                ",       "Displays the effect of each argument during processing"], [Cyan, Gray]);
    write.Line(["-help                   ",       "This page"], [Cyan, Gray]);
    write.Line();
    write.Line(["Parameters marked with ","+"," can take multiple strings, or pairs of multiple for ","-replace"], [Gray,Cyan,Gray,Cyan]);
    write.Line();
    Console.ForegroundColor = previousColor;
}

class Argument
{
    internal string Name;
    internal List<string> Subargs = [];

    public Argument(string name)
    {
        this.Name = name;
    }
}