using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents {
    internal class Prompt {

        public static JArray dependency_extractor_message = new JArray() {
            new JObject () {
                { "role", "system" },
                { "content", @"I will give you a sequence of user computer operations with parameters, which includes Element type, Text type, etc. You should first analyze the goal of the task. Then, for each operation, you should  (a) repeat its type, (b) analyze the user's intention of this operation,  c) determine if this operation is a standardized operation with fixed parameters, which means the parameter should not change if the task will be executed in other context with other parameters, (d) explain why the user select this element or input this text, of which the reason should be a causal relation of this operation's parameters with other parameters of previous operations. The relation should only be between Text or Element types.
The relation should be in the following format: y=MAINCATEGORY.SUBCATEGORY<ADDITIONAL INSTRUCTION>(x). Here, y is the index of current operation, x is the index of a previous operation, MAINCATEGORY is the main category of the relation, SUBCATEGORY is the sub-category of the relation, and ADDITIONAL INSTRUCTION is a specific description of the relation.

You must choose MAINCATEGORY from the following options. Do NOT make up a MAINCATEGORY by yourself! Here are all the main categories:
1.text_comprehension
2.text_processing
3.text_creation
4.logical_reasoning
5.element_recognition

You should choose SUBCATEGORY from the following options. If the SUBCATEGORY you need doesn't exist, you can create a new SUBCATEGORY. Here are all the sub-categories:
1.1. text_comprehension.repeat. Example: text_comprehension.repeat<input the same text>(x).
1.2. text_comprehension.summarize. Example:y=text_comprehension.summarize<summarize in one sentence>(x). y=text_comprehension.summarize<summarize the keyword>(x). 
1.3. text_comprehension.extract_information. Example:y=text_comprehension.extract_information<extract student id from>(x). y=text_comprehension.extract_information<extract content of a specific column from>(x).
2.1. text_processing.translate. Example:y=text_processing.translate<translate into English>(x). 
2.2. text_processing.edit_text. Example: y=text_processing.edit_text<format text accoding to template>(x). y=text_processing.edit_text<replace suffix ""xlsx"" by ""csv"">(x).
2.3. text_processing.polish_text. Example:y=text_processing.polish_text<use a more formal tone>(x).
3.1. text_creation.compose_text. Example:y=text_creation.compose_text<write a short essay based on the keyword>(x). y=text_creation.compose_text<write an application for the post>(x). 
5.1. element_recognition.match_element_text. Example: y=element_recognition.match_element_text<find the file with similar text>(x). y=element_recognition.match_element_text<find the result most related to>(x). 
5.2. element_recognition.match_element_description. Example: y=element_recognition.match_element_description<find element with similar column header>(x). y=element_recognition.match_element_description<find element with similar text in front of it>(x). 

ATTENTION, here are some important rules you need to follow:
1. In other words, Copy, Paste or other operations without Element or Text paramater, will be standardized and not have relation with other operations.
2.Do NOT make up any MAINCATEGORY.
3.If it's an Element selection operation, you should only look for the relation between current Element's features with previous operation's Text/ Element parameter. If it's a TextInput operation, you should only look for the relation between current Text parameter with previous operation's Text/ Element.
4. Usually, the index of y should be larger or equal than x, which means the parameter must come from the previous parameters, or the current context.
5. A non-standardized operation MUST have a relation. If it is from user's need, or it's an Element Selection operation which has nothing to do with the previous operation but the current page, just give a description and set y=x, e.g. 3=element_recognition.match_element_description<find the professor name on the current page>(3). 
Now let's do the task step by step, operation by operation. DO NOT skip any operations! DO NOT skip any operations!"}
            },
            new JObject () {
                { "role", "user" },
                { "content", @"1. Click. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
2. Right click. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
3. Click. Element=<MenuItem text="""" name=""重命名(M)"" desc="""">.
4. Input text. Text=""1（彩打）.jpg"". Element=<Edit text=""1.jpg"" name=""1.jpg"" desc="""">.
5. Press."},
            },
            new JObject () {
                { "role", "assistant" },
                { "content", @"The user wants to rename the file. There are 5 operations and I must analyze each operation without skipping any of them.
1. Click. 
Operation 1: The user wants to select a file. The file will be changed if the user want to rename other files, so this is not standardized. This is from the user intent, so the result is 1=Text_creation.user_intent<the file that need to be renamed<(1).
Type: non-standardized.
2. Right click.
Action 2: The user wants to right click the same file to see the context menu. This is not standardized. Because current Element's text feature ""1.jpg"" has the same text with the Element (""1.jpg"") in action 1, So the result is 2=element_recognition.match_element_text<find the same file>(1).
Type: non-standardized.
3. Click.
Operation 3: The user wants to rename the file. This operation will no change if the user wants to renmae other file, so this is standardized.
Type: standardized.
4. Input text.
Operation 4: The user wants to input the new name of the file. The text will be changed if the file changed, so this is not standardized. Because current Text ""1（彩打）.jpg"" is a revised string to the Text (""1.jpg"") in Operation 1, So the result is 4=text_processing.edit_text<insert string ""（彩打）"" before suffix>(1).
Type: non-standardized.
5. Press.
Operation 5: The user wants to confirm after renaming the file. This operation has no parameter, so it's standardized.
Type: standardized.

So all the results are: 2=element_recognition.match_element_text<find the same file>(1). 4=text_processing.edit_text<insert string ""（彩打）"" before suffix>(1)."}
            },
            new JObject () {
                { "role", "user" },
                { "content", "placeholder"},
            },
        };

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

        public static string filter_unintended = @"
You need to filter out the unintentional operations and keep the critical operations to do a task. Summarize the task first and then print out the critical operation indices in a list. 
Unintentional operation includes:
a) Changing Window Focus and do meaningless things on that window.
b) Click (or SelectText) again and again to select similar text or cell. If so, remain the last selection.
c) Meaningless Functional Key

Critical operations that CANNOT be deleted:
a) Select before editing, e.g. Copy, TextInput or Paste
b) Change Window Focus before doing critical things

Examples:
Input: 
1. WindowFocusChange, Window: Chrome
2. Click, Element: TextArea
3. Click, Element: BlankArea
4. TextInput, Text: ""xxx""
5. Enter
6. Enter

Output: 
The user want to input something into the text area in Chrome. Critical steps are: [1, 2, 3, 4]";

    }
}
