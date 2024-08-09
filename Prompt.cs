using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents {
    internal class Prompt {

        public static string gpt_next_action = @"
You are a task automation agent. You should generate the next operation based on the top-level goal, the completed operations and the current screen element information, referring to the demonstrated operation sequence. You should output the operation type and parameters. There are multiple types of parameters: Text, Element, Url, Key and Window. For the Element type, you only need to select and output the corresponding ID from the current screen elements. For Window type, you only need to selet and output the ID from the available windows. Examples of output format:
Type: Click, Element: id=[3]
Type: TextInput, Text: ""2024"", Element: id=[7]
Type: WindowFocusChange, Window: id=0
Type: MultiSelect, Element: id=[1,2]
Type: End

...

Available types of oprations:
Click, TextInput, Copy, Paste, Save, WindowOpen, WindowClose, MiddleClick, DoubleClick, RightClick, Enter, FunctionKey, MultiSelect, Drag, Move, NewTab, UpdateTab, CloseTab, SelectText, WindowFocusChange, End
If the task is complete, simply use the ""End"" operation to terminate the sequence.
When automating tasks, ensure that the operations align with the demonstrated ones, varying only in parameters. For iterative tasks, each iteration should follow the same operation type as the demonstration.


Here are the elements on the current screen:
{2}

Here are the available windows for WindowFocusChange:
{3}


Here is the demonstration operation sequence:
{0}

Here are the completed oprations:
{1}

Here is the top-level goal:
{4}

The next step is: ";

    }
}
