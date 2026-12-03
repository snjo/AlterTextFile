# AlterTextFile




Processes a text file to remove unwanted lines or strings, or change codepage

By Andreas Aakvik Gogstad

Source code repository: https://github.com/snjo/altertextfile

## Command line
	ALTERTEXTFILE.EXE -source FILENAME [-target FILENAME] (arguments)

## Command line arguments

|  Argument      | Parameters             | Function                                                             |
|----------------|------------------------|----------------------------------------------------------------------|
| -source        | FILEPATH               | The file to read from                                                |
| -target        | FILEPATH               | The file to write to                                                 |
| -samefile      |                        | Input and output to the same file (unless -target is also specified) |
| -regex         |                        | Use regular expressions to parse -rlcontains, -rlexact and -replace  |
| -inencoding    | CODEPAGE               | Read source file using UTF8/Latin1/865...                            |
| -outencoding   | CODEPAGE               | Write to target file using UTF8/Latin1/865...                        |
| -rlblank       |                        | removes blank lines                                                  |
| -rlfirst       | number                 | remove n number of lines from start of file                          |
| -rllast        | number                 | remove n number of lines from end of file                            |
| -rlcontains    | "text" +               | remove lines containing string (case insensitive)                    |
| -rlexact       | "text" +               | remove lines containing an exact match (case insensitive)            |
| -contains      | "text" +               | Removes all lines not matching one of the arguments                  |
| -matchall      | "text" +               | Must match all of the arguments when using -contains                 |
| -casesensitive |                        | Use strict case matching                                             |
| -replace       | "oldText" "newText" ++ | replace all instances of a string with (always case sensitive)       | 
| -trim          |                        | Trim white space at the start and end of lines                       |
| -verbose       |                        | Displays the effect of each argument during processing               |
| -help          |                        | This page                                                            |

## Arguments with multiple parameters
Arguments marked with + can take up to 10 parameters.
In the case of Replace, they must be in pairs, or they will be skipped

	Example: -rlcontains "Lorem" "Ipsum dolor" > Removes lines wit any of the two arguments
	Example: -replace "Lorem" "Ipsum" "Dolor" "Sit" > Replaces Lorem with Ipsum and Dolor with Sit

## Testing output without writing to a file
You can skip the -target argument to just see the how many lines would be changed, without writing to a file.  
You should enable -verbose to get any use out of this.

## Escaping text starting with -
If you need to match to text in the file starting with `-`, use the escape character `\` (backslash) at the start of the string

	Example: -rlcontains "\---" > Removes lines starting with ---

## Output
You can use the same filepath as both source and target, but the program will not default to that, you must manually specify the target parameter.

## Encoding
If you see incorrect characters in the output, specify the -inencoding parameter. If you're unsure of the file's encoding, try opening it in Notepad++ and checking the Encoding menu.

You only need to change the -outencoding if the receiving system isn't expecting a UTF-8 file.

## Valid code pages
	default
	utf8 / utf-8
	utf8bom / utf-8-bom
	latin1
	ascii
	numbered codepage (ex. 865 for Nordic DOS)
	
Other named codepages will be evaluated by .net Encoding.GetEncoding
