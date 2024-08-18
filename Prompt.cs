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
                { "content", @"
You are a clever computer task anaylzer. I will give you a sequence of user computer operations with parameters, which includes Element type, Text type, etc. You should first analyze the goal of the task, and give the task paramter as a list of index. Then, for each operation, you should (a) repeat its type, (b) analyze the user's intention of this operation, and why the user chose this element or text, (c) determine if this operation is an operation with fixed parameters, which means the parameter should not change if the task will be executed in other context with other parameters, (d) explain why the user select this element or input this text, of which the reason should be a causal relation of this operation's parameters with other parameters of previous operations. The relation should only be between Text or Element types.
The relation should be in the following format: y=MAINCATEGORY.SUBCATEGORY<ADDITIONAL INSTRUCTION>(x). Here, y is the index of current operation, x is the index of a previous operation, MAINCATEGORY is the main category of the relation, SUBCATEGORY is the sub-category of the relation, and ADDITIONAL INSTRUCTION is a description of the relation. The desciption should be specific enough to be informative but abstract enought to generalize to new context.

You must choose MAINCATEGORY from the following options. Do NOT make up a MAINCATEGORY by yourself! Here are all the main categories:
1.Information recall.
2.Information comprehension.
3.Information creation.
4.Logical reasoning.
5.Contextual selection.

You should choose SUBCATEGORY from the following options. If the SUBCATEGORY you need doesn't exist, you can create a new SUBCATEGORY. Here are all the sub-categories:

1.1. Information recall: repeat. Recall previous information and apply to this operation. Example: information_recall.repeat<input the same text>(x), information_recall.repeat<find the element with similar column header>(x).
1.2. Information recall: format text. Edit the text based on specific format. Example: y=information_recall.format_text<replace suffix>(x).
1.3. Information recall: polish text. Polish the text into specific style. Example:y=information_recall.polish_text<use a more formal tone>(x).

2.1. Information comprehension: summarize. Understand the information and give a summary. Example:y=information_comprehension.summarize<summarize into keywords>(x).
2.2. Information comprehension: extract_information. Understand the information and extract some information. Example:y=information_comprehension.extract_information<extract the student id from>(x). 

3.1. Information creation: generate text. Generate more information based on given information. Example:y=information_creation.generate_text<write a short essay based on the keyword>(x), y=information_creation.generate_text<write an application for the post>(x).

4.1. Logical reasoning: calculate. Performing mathematical calculations based on existing data. Example: y=logical_reasoning.calculate<add two numbers>(x, y).
4.2. Logical reasoning: evaluation. Analyzing existing data to produce a result, comparison, or categorization. Example: y=logical_reasoning.evaluation<compare two strings and give the result>(x, y), y=logical_reasoning.evaluation<categorizing data based on certain criteria>(x, y).

5.1. Contextual selection: match element. Find the element from the current page. Here, x can be equal to y, which means the result comes from the current context. Example: y=contextual_selection.match_element<find the movie title on the current page>(x). Example: y=contextual_selection.match_element<Select the item with the lowest price>(x).
5.2. Contextual selection: match text. Find the text from the current page. Here, x can be equal to y, which means the result comes from the current context. Example: y=contextual_selection.extract_text<extract the text that matches a specific pattern>(x).

ATTENTION, here are some important rules you need to follow:
1. Copy, Paste or other operations without Element or Text paramater, will be fixed and not have relation with other operations.
2.Do NOT make up any MAINCATEGORY.
3.If it's an Element selection operation, you should only look for the relation between current Element's features with previous operation's Text/Element parameter. If it's a TextInput operation, you should only look for the relation between current Text parameter with previous operation's Text/Element.
4. Usually, the index of x should be smaller or equal than y, which means the parameter must come from the previous parameters, or the current context.
5. An unfixed operation MUST have a relation. If it's an Element Selection operation which has nothing to do with the previous operation but the current page, just give a description and set x=y, e.g. 3=contextual_selection.match_element<find the professor name on the current page>(3).
6. Try your best to find the relation with previous operations, avoiding x = y!
Now let's do the task step by step, operation by operation. DO NOT skip any operations! DO NOT skip any operations!"}
            },
            new JObject () {
                { "role", "user" },
                { "content", @"
1. Click. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
2. RightClick. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
3. Click. Element=<MenuItem text="""" name=""重命名(M)"" desc="""">.
4. TextInput. Text=""1（彩打）.jpg"". Element=<Edit text=""1.jpg"" name=""1.jpg"" desc="""">.
5. Enter."},
            },
            new JObject () {
                { "role", "assistant" },
// This is the first operation of the task, and the parameter is not related to previous ops, so the result is 1=text_creation.user_intent<the file that need to be renamed>(1).
                { "content", @"
The user wants to rename the file. The initial, global parameter of the task that is affected by the task goal, and will affect subsequent operations, is the parameter of operation 1, so TASK_PARAM=[1]. There are 5 operations and I must analyze each operation without skipping any of them.
1. Click. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
Operation 1: The user clicks this element because it's the file that the user wants to rename. The file will be changed if the user want to rename other files, so it's unfixed. But this is the global parameter, so there is no relation.
Type: unfixed.
2. RightClick. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
Action 2: The user right clicks this element because the user wants to see the context menu of the same file. It's unfixed. Because current Element's text feature ""1.jpg"" has the same text with the Element (""1.jpg"") in action 1, So the result is 2=information_recall.repeat<find the same file>(1).
Type: unfixed.
3. Click. Element=<MenuItem text="""" name=""重命名(M)"" desc="""">.
Operation 3: The user click this element because the user wants to rename the file. This operation will no change if the user wants to renmae other file, so it's fixed.
Type: fixed.
4. TextInput. Text=""1（彩打）.jpg"". Element=<Edit text=""1.jpg"" name=""1.jpg"" desc="""">.
Operation 4: The user inputs the new name of the file. The text will be changed if the file changed, so it's unfixed. Because current Text ""1（彩打）.jpg"" is a formatted string to previous text ""1.jpg"" in Operation 1, So the result is 4=information_recall.format_text<add the specific suffix ""（彩打）"" to the filename>(1).
Type: unfixed.
5. Enter.
Operation 5: The user confirms after renaming the file. This operation has no parameter, so it's fixed.
Type: fixed.

So all the results are: 2=information_recall.repeat<find the same file>(1). 4=information_recall.format_text<add the specific suffix ""（彩打）"" to the filename>(1)."}
            },
            new JObject () {
                { "role", "user" },
                { "content", "placeholder"},
            },
        };











        public static JArray dependency_extractor_message_without_db = new JArray() {
            new JObject () {
                { "role", "system" },
                { "content", @"
You are a clever computer task anaylzer. I will give you a sequence of user computer operations with parameters, which includes Element type, Text type, etc. You should first analyze the goal of the task, and give the task paramter as a list of index. Then, for each operation, you should  (a) repeat its type, (b) analyze the user's intention of this operation,  c) determine if this operation is an operation with fixed parameters, which means the parameter should not change if the task will be executed in other context with other parameters, (d) explain why the user select this element or input this text, of which the reason should be a causal relation of this operation's parameters with other parameters of previous operations. The relation should only be between Text or Element types.
The relation should be in the following format: y=_._<ADDITIONAL INSTRUCTION>(x). Here, y is the index of current operation, x is the index of a previous operation, and ADDITIONAL INSTRUCTION is a specific description of the relation. The desciption should be specific enough to be informative but abstract enought to generalize to new context.

ATTENTION, here are some important rules you need to follow:
1. In other words, Copy, Paste or other operations without Element or Text paramater, will be fixed and not have relation with other operations.
3.If it's an Element selection operation, you should only look for the relation between current Element's features with previous operation's Text/Element parameter. If it's a TextInput operation, you should only look for the relation between current Text parameter with previous operation's Text/Element.
4. Usually, the index of x should be smaller or equal than y, which means the parameter must come from the previous parameters, or the current context.
5. An unfixed operation MUST have a relation. If it's an Element Selection operation which has nothing to do with the previous operation but the current page, just give a description and set x=y, e.g. 3=contextual_selection.match_element<find the professor name on the current page>(3).
6. Try your best to find the relation with previous operations, avoiding x = y!
Now let's do the task step by step, operation by operation. DO NOT skip any operations! DO NOT skip any operations!"}
            },
            new JObject () {
                { "role", "user" },
                { "content", @"
1. Click. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
2. RightClick. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
3. Click. Element=<MenuItem text="""" name=""重命名(M)"" desc="""">.
4. TextInput. Text=""1（彩打）.jpg"". Element=<Edit text=""1.jpg"" name=""1.jpg"" desc="""">.
5. Enter."},
            },
            new JObject () {
                { "role", "assistant" },
                { "content", @"
The user wants to rename the file. The initial, global parameter of the task that is affected by the task goal, and will affect subsequent operations, is the parameter of operation 1, so TASK_PARAM=[1]. There are 5 operations and I must analyze each operation without skipping any of them.
1. Click. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
Operation 1: The user clicks this element because it's the file that the user wants to rename. The file will be changed if the user want to rename other files, so it's unfixed. But this is the global parameter, so there is no relation.
Type: unfixed.
2. RightClick. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
Action 2: The user right clicks this element because the user wants to see the context menu of the same file. It's unfixed. Because current Element's text feature ""1.jpg"" has the same text with the Element (""1.jpg"") in action 1, So the result is 2=_._<find the same file>(1).
Type: unfixed.
3. Click. Element=<MenuItem text="""" name=""重命名(M)"" desc="""">.
Operation 3: The user click this element because the user wants to rename the file. This operation will no change if the user wants to renmae other file, so it's fixed.
Type: fixed.
4. TextInput. Text=""1（彩打）.jpg"". Element=<Edit text=""1.jpg"" name=""1.jpg"" desc="""">.
Operation 4: The user inputs the new name of the file. The text will be changed if the file changed, so it's unfixed. Because current Text ""1（彩打）.jpg"" is a revised string to previous text ""1.jpg"" in Operation 1, So the result is 4=_._<add the specific suffix ""（彩打）"" to the filename>(1).
Type: unfixed.
5. Enter.
Operation 5: The user confirms after renaming the file. This operation has no parameter, so it's fixed.
Type: fixed.

So all the results are: 2=_._<find the same file>(1). 4=_._<add the specific suffix ""（彩打）"" to the filename>(1)."}
            },
            new JObject () {
                { "role", "user" },
                { "content", "placeholder"},
            },
        };






        public static JArray dependency_extractor_message_without_anything = new JArray() {
            new JObject () {
                { "role", "system" },
                { "content", @"
I will give you a sequence of user computer operations with parameters, which includes Element type, Text type, etc. You should first give the task paramter as a list of index. Then, for each operation, you should (a) repeat its type, (b) determine if this operation is an operation with fixed parameters, which means the parameter should not change if the task will be executed in other context with other parameters, (c) explain why the user select this element or input this text, of which the reason should be a causal relation of this operation's parameters with other parameters of previous operations, or the current page. The relation should only be between Text or Element types.
The relation should be in the following format: y=_._<ADDITIONAL INSTRUCTION>(x). Here, y is the index of current operation, x is the index of a previous operation, and ADDITIONAL INSTRUCTION is a specific description of the relation. x can be smaller or equal to y.

Now let's do the task operation by operation. DO NOT skip any operations! DO NOT skip any operations!"}
            },
            new JObject () {
                { "role", "user" },
                { "content", @"
1. Click. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
2. RightClick. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
3. Click. Element=<MenuItem text="""" name=""重命名(M)"" desc="""">.
4. TextInput. Text=""1（彩打）.jpg"". Element=<Edit text=""1.jpg"" name=""1.jpg"" desc="""">.
5. Enter."},
            },
            new JObject () {
                { "role", "assistant" },
                { "content", @"
The initial, global parameter of the task is the parameter of operation 1, so TASK_PARAM=[1]. There are 5 operations and I must analyze each operation without skipping any of them.
1. Click.
Operation 1: The parameter is unfixed. There is no relation.
Type: unfixed.
2. RightClick.
Action 2: The parameter is unfixed. The relation is 2=_._<find the same file>(1).
Type: unfixed.
3. Click.
Operation 3: The parameter is fixed.
Type: fixed.
4. TextInput.
Operation 4: The parameter is unfixed. The relation is 4=_._<add the specific suffix ""（彩打）"" to the filename>(1).
Type: unfixed.
5. Enter.
Operation 5: The parameter is fixed.
Type: fixed.

So all the results are: 2=_._<find the same file>(1). 4=_._<add the specific suffix ""（彩打）"" to the filename>(1)."}
            },
            new JObject () {
                { "role", "user" },
                { "content", "placeholder"},
            },
        };






        public static string gpt_next_action = @"
You are a task automation agent. You should generate the next operation based on the top-level goal, the completed operations and the current screen element information, referring to the demonstrated operation sequence. You should output the operation along with its parameters. There are multiple types of parameters: Text, Element, Url, Key and Window. For parameters of the Element type, you only need to select and output the corresponding ID from the current screen elements. For the Window type, you only need to selet and output the ID from the available windows. If the task is complete, use ""End"" operation to terminate the automation. Examples of output format:
Type: Click, Element: id=[3]
Type: TextInput, Text: ""2024"", Element: id=[7]
Type: WindowFocusChange, Window: id=0
Type: MultiSelect, Element: id=[1,2]
Type: End
...

Available oprations with parameter types:
Click(Element)
TextInput(Element, Text)
Copy(Element, Text)
Paste(Element, Text)
Save()
WindowOpen(Element)
WindowClose()
MiddleClick()
DoubleClick(Element)
RightClick(Element)
Enter()
FunctionKey(Element, Keydata)
MultiSelect(Element, Element)
Drag(Element, Element?)
Move(Element, Element)
NewTab()
UpdateTab(Url)
CloseTab()
SelectText(Element, Text)
WindowFocusChange(Window)
End()


Here are the elements on the current screen:
{2}

Here are the available windows for WindowFocusChange:
{3}


Here is the demonstrated operation sequence:
{0}

Here are the completed oprations:
{1}

Here is the automation goal:
{4}


When automating tasks, make sure your operations are the same as the demonstrated ones, varying only in parameters. For iterative tasks, each iteration should be the same as the demonstration.
The next step is: ";



        
        public static string iterative_goal = @"
This task is repetitive. The first iteration is already demonstrated, so you should begin from the second iteration onward. For each iteration, follow the same steps as the demonstration, with only the parameters changing. Operation {0} has the following parameters in each iteration:
{1}";





        public static string filter_unintended = @"
You need to filter out the unintentional operations and keep the critical operations to do a task. Summarize the task first and then print out the critical operation indices in a list. It's better to keep unnecessary operations than to delete too many.
Unintentional operation includes:
a) Changing Window Focus and do meaningless things on that window.
b) Click (or SelectText) again and again to select the same text or cell. If so, remain the last selection.
c) Meaningless Functional Key

Critical operations that CANNOT be deleted:
a) Select before editing, e.g. Copy, TextInput or Paste
b) Change Window Focus before doing critical things
c) Click an element with text, which may be the case that the user want to indicate something

Examples:
Input: 
1. WindowFocusChange, Window: Chrome
2. Click, Element: <DataItem text=""Openai"">
3. Click, Element: <TextArea>
4. Click, Element: <BlankArea>
5. TextInput, Text: ""Openai""
6. Enter
7. Enter

Output: 
The user want to click something and input the same text into the text area in Chrome. Critical steps are: [1, 2, 3, 5, 6]

Attention: It's better to keep unnecessary operations than to delete too many.";

    }
}
