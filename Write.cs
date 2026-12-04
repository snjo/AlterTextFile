using System;
using System.Collections.Generic;
using System.Text;

namespace AlterTextFile
{
    public class Write
    {
        public bool verbose = false;

        public void Words(string message, ConsoleColor? color = null)
        {
            ConsoleColor defaultColor = Console.ForegroundColor;
            if (color != null)
            {
                Console.ForegroundColor = (ConsoleColor)color;
            }
            Console.Write(message);
            Console.ForegroundColor = defaultColor;
        }

        public void Line(string message, ConsoleColor? color = null)
        {
            ConsoleColor defaultColor = Console.ForegroundColor;
            if (color != null)
            {
                Console.ForegroundColor = (ConsoleColor)color;
            }
            Console.WriteLine(message);
            Console.ForegroundColor = defaultColor;
        }


        public void VerboseLine(string message, ConsoleColor? color = null)
        {
            if (verbose)
            {
                Line(message, color);
            }
        }

        public void VerboseLine(string[] messages, ConsoleColor[] colors)
        {
            if (verbose)
            {
                Line(messages, colors);
            }
        }

        public void Line(string[] messages, ConsoleColor[] colors)
        {
            ConsoleColor defaultColor = Console.ForegroundColor;
            for (int i = 0; i < messages.Length; i++)
            {
                if (i < colors.Length)
                {
                    Console.ForegroundColor = colors[i];
                }
                Console.Write(messages[i]);
            }
            Console.WriteLine();
        }

        public void Line()
        {
            Console.WriteLine();
        }

        

        public void WarningMessage(string message, int code = 1)
        {
            Line(message, ConsoleColor.Yellow);
        }

        public void ErrorMessageAndExit(string message, int code = 1)
        {
            ConsoleColor defaultColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(message);
            Console.WriteLine("For a list of arguments, use -help");
            Console.ForegroundColor = defaultColor;
            Environment.Exit(code);
        }
    }
}
