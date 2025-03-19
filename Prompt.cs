using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace WinEvents {
    internal class Prompt {

        public static JArray dependency_extractor_message = new JArray() {
            new JObject () {
                { "role", "system" },
                { "content", @"
You are a clever computer task analyzer. I will give you a sequence of user computer operations with parameters, which includes Element type, Text type, etc. You should first analyze the abstract and generalizable goal of the task, and give the global parameter of the task TASK_PARAM (If there are multiple, give the first). Then, for each operation, you should (a) repeat its type, (b) analyze the user's intention of this operation, and why the user chose this element or text, (c) determine if this operation is an operation with fixed parameters, which means the parameter should not change if the task will be executed in other context with other parameters, (d) explain why the user select this element or input this text, of which the reason should be a causal relation of this operation's parameters with other parameters of previous operations. The relation should only be between Text or Element types.
The relation should be in the following format: y=SUBCATEGORY.MAINCATEGORY<ADDITIONAL INSTRUCTION>(x). Here, y is the index of current operation, x is the index of a previous operation, MAINCATEGORY is the main category of the relation, SUBCATEGORY is the sub-category of the relation, and ADDITIONAL INSTRUCTION is a description of the relation. The description should be specific enough to be informative but abstract enough to generalize to new context. 

You must choose MAINCATEGORY from the following options. Do NOT make up a MAINCATEGORY by yourself! Here are all the main categories:
1.Information recall.
2.Information comprehension.
3.Information creation.
4.Logical reasoning. 
5.Contextual selection.

You can choose SUBCATEGORY from the following example options. If the SUBCATEGORY you need doesn't exist, you can create a new SUBCATEGORY. Here are examples of the sub-categories:


1.1. Information recall: repeat. Select an element or input something based on previously same or similar information. Example: repeat.information_recall<select the element with similar text>(x), repeat.information_recall<input the same text>(x).
1.2. Information recall: polish text. Polish the text into specific style. Example:y=polish_text.information_recall<use a more formal tone>(x).
1.3. Information recall: format text. Keep the original content intact while changing the format, structure, or presentation. Example: y=format_text.information_recall<replace suffix>(x), y=format_text.information_recall<structure previous data based on a specific format>(x).

2.1. Information comprehension: summarize. Understand the information and give a summary. Example:y=summarize.information_comprehension<summarize into keywords>(x).
2.2. Information comprehension: derive information. Understand the information and derive some information. Example:y=derive_information.information_comprehension<derive the student id from>(x). 

3.1. Information creation: generate. Generate or expanding new content, instead of merely adjusting the format of existing content. Example:y=generate.information_creation<write a short essay based on the keyword>(x), y=generate.information_creation<write an application for the post>(x).

4.1. Logical reasoning: calculate. Performing mathematical calculations based on existing data. Example: y=calculate.logical_reasoning<add two numbers>(x, y).
4.2. Logical reasoning: evaluation. Analyzing existing data to produce a result, comparison, or categorization. Example: y=evaluation.logical_reasoning<compare two strings and give the result>(x, y), y=evaluation.logical_reasoning<categorizing data based on certain criteria>(x, y).

5.1. Contextual selection: match element. Select the element from the current screen based on some criteria. Here, x can be equal to y, which means the result comes from the current context. Example: y=match_element.contextual_selection<find the movie title on the current screen>(x), y=match_element.contextual_selection<Select the item with the lowest price>(x).
5.2. Contextual selection: match text. Select the text from the current screen based on some criteria. Here, x can be equal to y, which means the result comes from the current context. Example: y=extract_text.contextual_selection<extract the text that matches a specific pattern>(x).

ATTENTION, here are some important rules you need to follow:
1. Copy, Paste or other operations without Element or Text parameter, will be fixed and not have relation with other operations.
2.Do NOT make up any MAINCATEGORY.
3.If it's an Element selection operation, you should only look for the relation between current Element's features with previous operation's Text/Element parameter. If it's a TextInput operation, you should only look for the relation between current Text parameter with previous operation's Text/Element.
4. Usually, the index of x should be smaller or equal than y, which means the parameter must come from the previous parameters, or the current context.
5. An unfixed operation MUST have a relation.
6. Try your best to find the relation with previous operations, avoiding x = y!
Now let's do the task step by step, operation by operation. DO NOT skip any operations! DO NOT skip any operations! Follow the output format of the example!"}
                //If it's an Element Selection operation which has nothing to do with the previous operation but the current screen, just give a description and set x=y, e.g. 3=contextual_selection.match_element<find the professor name on the current screen>(3).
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
The abstract task goal is to rename the file. The global parameter of the task, which is the target of the goal, is the file to be renamed, and the first unfixed operation is 1, so the first global parameter TASK_PARAM=1. There are 5 operations and I must analyze each operation without skipping any of them.
1. Click. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
Operation 1: The user clicks this element because it's the file that the user wants to rename. The file will be changed if the user want to rename other files, so it's unfixed. But this is the global parameter, so there is no relation.
Conclusion: unfixed.
2. RightClick. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
Operation 2: The user right clicks this element because the user wants to see the context menu of the same file. It's unfixed. Because current Element's text feature ""1.jpg"" has the same text with the Element (""1.jpg"") in operation 1, So the result is 2=repeat.information_recall<find the same file>(1).
Conclusion: unfixed.
3. Click. Element=<MenuItem text="""" name=""重命名(M)"" desc="""">.
Operation 3: The user click this element because the user wants to rename the file. This operation will no change if the user wants to rename other file, so it's fixed.
Conclusion: fixed.
4. TextInput. Text=""1（彩打）.jpg"". Element=<Edit text=""1.jpg"" name=""1.jpg"" desc="""">.
Operation 4: The user inputs the new name of the file. The text will be changed if the file changed, so it's unfixed. Because current Text ""1（彩打）.jpg"" is a formatted string to previous text ""1.jpg"" in Operation 1, So the result is 4=format_text.information_recall<add the specific suffix ""（彩打）"" to the filename>(1).
Conclusion: unfixed.
5. Enter.
Operation 5: The user confirms after renaming the file. This operation has no parameter, so it's fixed.
Conclusion: fixed."}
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
You are a clever computer task analyzer. I will give you a sequence of user computer operations with parameters, which includes Element type, Text type, etc. You should first analyze the abstract and generalizable goal of the task, and give the global paramter of the task TASK_PARAM (If there are multiple, give the first). Then, for each operation, you should  (a) repeat its type, (b) analyze the user's intention of this operation,  c) determine if this operation is an operation with fixed parameters, which means the parameter should not change if the task will be executed in other context with other parameters, (d) explain why the user select this element or input this text, of which the reason should be a causal relation of this operation's parameters with other parameters of previous operations. The relation should only be between Text or Element types.
The relation should be in the following format: y=_._<ADDITIONAL INSTRUCTION>(x). Here, y is the index of current operation, x is the index of a previous operation, and ADDITIONAL INSTRUCTION is a specific description of the relation. The description should be specific enough to be informative but abstract enough to generalize to new context.

ATTENTION, here are some important rules you need to follow:
1. In other words, Copy, Paste or other operations without Element or Text parameter, will be fixed and not have relation with other operations.
3.If it's an Element selection operation, you should only look for the relation between current Element's features with previous operation's Text/Element parameter. If it's a TextInput operation, you should only look for the relation between current Text parameter with previous operation's Text/Element.
4. Usually, the index of x should be smaller or equal than y, which means the parameter must come from the previous parameters, or the current context.
5. An unfixed operation MUST have a relation.
6. Try your best to find the relation with previous operations, avoiding x = y!
Now let's do the task step by step, operation by operation. DO NOT skip any operations! DO NOT skip any operations! Follow the output format of the example!"}
                 //If it's an Element Selection operation which has nothing to do with the previous operation but the current screen, just give a description and set x=y, e.g. 3=_._<find the professor name on the current screen>(3).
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
The abstract task goal is to rename the file. The global parameter of the task, which is the target of the goal, is the file to be renamed, and the first unfixed operation is 1, so the first global parameter TASK_PARAM=1. There are 5 operations and I must analyze each operation without skipping any of them.
1. Click. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
Operation 1: The user clicks this element because it's the file that the user wants to rename. The file will be changed if the user want to rename other files, so it's unfixed. But this is the global parameter, so there is no relation.
Conclusion: unfixed.
2. RightClick. Element=<Edit text=""1.jpg"" name=""名称"" desc="""">.
Operation 2: The user right clicks this element because the user wants to see the context menu of the same file. It's unfixed. Because current Element's text feature ""1.jpg"" has the same text with the Element (""1.jpg"") in operation 1, So the result is 2=_._<find the same file>(1).
Conclusion: unfixed.
3. Click. Element=<MenuItem text="""" name=""重命名(M)"" desc="""">.
Operation 3: The user click this element because the user wants to rename the file. This operation will no change if the user wants to rename other file, so it's fixed.
Conclusion: fixed.
4. TextInput. Text=""1（彩打）.jpg"". Element=<Edit text=""1.jpg"" name=""1.jpg"" desc="""">.
Operation 4: The user inputs the new name of the file. The text will be changed if the file changed, so it's unfixed. Because current Text ""1（彩打）.jpg"" is a revised string to previous text ""1.jpg"" in Operation 1, So the result is 4=_._<add the specific suffix ""（彩打）"" to the filename>(1).
Conclusion: unfixed.
5. Enter.
Operation 5: The user confirms after renaming the file. This operation has no parameter, so it's fixed.
Conclusion: fixed.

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
I will give you a sequence of user computer operations with parameters, which includes Element type, Text type, etc. You should first give the task parameter TASK_PARAM (if there are multiple, print the first. Then, for each operation, you should (a) repeat its type, (b) determine if this operation is an operation with fixed parameters, which means the parameter should not change if the task will be executed in other context with other parameters, (c) explain why the user select this element or input this text, of which the reason should be a causal relation of this operation's parameters with other parameters of previous operations, or the current screen. The relation should only be between Text or Element types.
The relation should be in the following format: y=_._<ADDITIONAL INSTRUCTION>(x). Here, y is the index of current operation, x is the index of a previous operation, and ADDITIONAL INSTRUCTION is a specific description of the relation. Attention, x MUST be smaller or equal to y, and when x = y, it means the parameter is related to the current screen.

Now let's do the task operation by operation. DO NOT skip any operations! DO NOT skip any operations! Follow the output format of the example!"}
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
                //new name, which are the parameters of operation 1 and 4,
                { "content", @"
The global parameter of the task, which is the target of the goal, is the file to be renamed, and the first unfixed operation is operation 1, so the first global parameter TASK_PARAM=1. There are 5 operations and I must analyze each operation without skipping any of them.
1. Click.
Operation 1: The parameter is unfixed. There is no relation.
Conclusion: unfixed.
2. RightClick.
Operation 2: The parameter is unfixed. The relation is 2=_._<find the same file>(1).
Conclusion: unfixed.
3. Click.
Operation 3: The parameter is fixed.
Conclusion: fixed.
4. TextInput.
Operation 4: The parameter is unfixed. The relation is 4=_._<add the specific suffix ""（彩打）"" to the filename>(1).
Conclusion: unfixed.
5. Enter.
Operation 5: The parameter is fixed.
Conclusion: fixed.

So all the results are: 2=_._<find the same file>(1). 4=_._<add the specific suffix ""（彩打）"" to the filename>(1)."}
            },
            new JObject () {
                { "role", "user" },
                { "content", "placeholder"},
            },
        };






        public static JArray gpt_next_action = new JArray() {
            new JObject() {
                { "role", "system" },
                { "content", @"
-- Goal --
You are a task automation agent. You should generate the next operation based on the automation instruction, the already automated operations and the current screen information, referring to the demonstrated operation sequence. You should first analyze the goal of the task , and then analyze the intent of this operation before giving the answer.
Attention: When automating tasks, make sure your operations are the same as the demonstrated ones, with only the parameters changing. For repetitive tasks, the demonstration is the first iteration, and you should begin from the second iteration onward. Each iteration should follow the same operations as the demonstration.
You should output the operation along with its parameters. There are multiple types of parameters: Text, Element, Url, Key and Window. For parameters of the Element type, you only need to select and output the corresponding ID as a LIST from the current screen elements. For the Window type, you only need to select and output the ID from the available windows. If the task is complete, use ""End"" operation to terminate the automation. 

-- Available Operations with Parameter types --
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
""

-- Example 1 --
Input:
Available elements on the current screen:
<DataItem id=""0"" text=""2024"" name=""A2"">
<DataItem id=""1"" text=""2025"" name=""A3"">
<DataItem id=""2"" text=""2026"" name=""A4"">
…

Demonstrated operation sequence:
1. Type: WindowFocusChange, Window: Excel.
2. Type: Click, Element: <DataItem text=""2024"" name=""A2"">.
3. Type: Copy,

Automation instruction:
我想依次复制剩下的单元格的内容。
This task is repetitive. The first iteration is already demonstrated.
At this iteration, operation 2's parameters is: 
<DataItem text=""2025"" name=""A3"">

Already automated operations:
1. Type: WindowFocusChange, Window: Excel.

The next automated operation should be Click. You MUST provide the most likely parameters, even if the information is incomplete.

Output: 
This task is to copy the content of all the cells. The next step is corresponded to operation 2 in the demonstrated sequence. I should click the target of this iteration, so the next step is:
Type: Click, Element: id=[1]

-- Example 2 --
Input:
Available elements on the current screen:
<DIV id=""0"" text="""" name=""输入框"">
…

Demonstrated operation sequence:
1. Type: Click, Element: <Div text="""" name=""输入框"">.
2. Type: TextInput, Text: ""北京是一座美好的城市"", Element: <Div text="""" name=""输入框"">.

Automation instruction:
帮我写一段关于“上海”的介绍。

Already automated operations:
1. Type: Click, Element: <Div text="""" name=""输入框"">.

The next automated operation should be TextInput. You MUST provide the most likely parameters, even if the information is incomplete.

Output:
This task is to write an introduction. The next step is corresponded to operation 2 in the demonstrated sequence. I should write an introduction about “上海”, so the next step is:
Type: TextInput, Text: ""上海是一座繁华的都市，有东方明珠之美称。"", Element: id=[0]

-- Example format of other outputs --
Type: WindowFocusChange, Window: id=[0]
Type: MultiSelect, Element: id=[1,2]
Type: Move, Element: id=[1,2]
Type: End
..."},
            },
            new JObject () {
                { "role", "user" },
                { "content", @"
Available elements on the current screen:
{2}

Available windows for WindowFocusChange on the current screen:
{3}


Demonstrated operation sequence:
{0}

Already automated operations:
{1}

Automation instruction:
{4}

The next automated operation should be {5}. You MUST provide the most likely parameters, even if the information is incomplete."},
            },
             
        }; 


        

        public static string iterative_goal = @"
This task is repetitive. The first iteration is already demonstrated.";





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








        // TaskMind - Run
        public static string element_infer = @"
-- Goal --
You are an intelligent task automation agent. You need to choose the most possible element(s) y that should be click or select from the available elements on the current screen, based on the instruction, and print out the element id in the list format id=[""<the chosen id>"", ..]. There might be multiple elements.
Your output choice y must follow an instruction to explain why to choose this element, and an an input element x (optional). An example of another choice with the same instruction and different input x is given.

-- Available elements on the current screen --
{0}

-- Example --
Instruction: {1}
{2}
{3}

-- Current --
Instruction: {1}
{4}

Even if there are no suitable options, you MUST give the most possible one and provide the choice. You must print out the element ID (NOT element name!) in the list format id=[""<the chosen id>"", ..]. Avoid lengthy explanation. You must find the corresponding id of the dataitem, instead of the cell name.
Your answer about new y: 
";



    }
}
