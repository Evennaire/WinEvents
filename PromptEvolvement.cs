using Newtonsoft.Json.Linq;
using Sunny.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace WinEvents
{
    public class PromptEvolvement
    {
        //public static string prompt1EvolvedFilePath = Path.Combine(Utils.res_dir, "prompt1_evolved.txt");
        public static string prompt1EvolvedFilePath1 = Path.Combine(Utils.res_dir, "prompt1_evolved.json");

        public static bool modify_rule(int rule_index, string rule_content_old, string rule_content_new)
        {
            Trace.WriteLine("【修改A】modify_rule: rule_index=" + rule_index + ", rule_content_old = " + rule_content_old + ", rule_content_new=" + rule_content_new);
            string prompt = read_prompt_file();
            MatchCollection rule_content_matches = Regex.Matches(prompt, rule_content_old);
            //case1 直接替换
            if(rule_content_matches.Count > 0)
            {
                string rule_edit_pattern = @"\d\.(.*)";
                //处理rule_content_old，去掉多余序号
                MatchCollection rule_old_matches = Regex.Matches(rule_content_old, rule_edit_pattern);
                if (rule_old_matches.Count > 0)
                    rule_content_old = rule_old_matches[0].Groups[1].Value;
                //处理rule_content_new，去掉多余序号
                MatchCollection rule_new_matches = Regex.Matches(rule_content_new, rule_edit_pattern);
                if (rule_new_matches.Count > 0)
                    rule_content_new = rule_new_matches[0].Groups[1].Value;
                // 替换
                string updatedPrompt = prompt.Replace(rule_content_old, rule_content_new);
                Trace.WriteLine("updatedPrompt = " + updatedPrompt);
                write_prompt_file(updatedPrompt);
                return true;
            }
            else
            {
                //todo gpt没有正确重复rule_content_old时，替换第rule_index条规则
                Trace.WriteLine("rule_content_old not found!");
            }
            
            return false;
        }

        public static bool add_rule(string rule_content_new)
        {
            Trace.WriteLine("【修改B】add_rule: rule_content_new=" + rule_content_new);
            string prompt = read_prompt_file();
            //统计现有rule条数
            string rule_database_pattern = @"Here are the rules from RULE-DATABASE:(.*?)Now let's do the task step by step";
            string rule_pattern = @"\d\.(.*?)\n";
            MatchCollection rule_database_matches = Regex.Matches(prompt, rule_database_pattern, RegexOptions.Singleline);
            if(rule_database_matches.Count > 0)
            {
                string rule_database_str = rule_database_matches[0].Groups[1].Value;
                MatchCollection rule_matches = Regex.Matches(rule_database_str, rule_pattern);
                int ruleCount = rule_matches.Count;
                if(ruleCount == 0){
                    Trace.WriteLine("error: rule_matches not found");
                    return false;
                }
                //得到新rule的序号
                string new_rule_index = (ruleCount + 1).ToString();
                Trace.WriteLine("new_rule_index=" + new_rule_index);
                //处理rule_content_new，去掉多余序号
                string rule_edit_pattern = @"\d\.(.*)";
                MatchCollection rule_edit_matches = Regex.Matches(rule_content_new, rule_edit_pattern);
                if (rule_edit_matches.Count > 0)
                    rule_content_new = rule_edit_matches[0].Groups[1].Value;
                //插入新rule  
                int insertionIndex = prompt.IndexOf("\n\nNow let's do the task step by step.");
                if (insertionIndex >= 0)
                {
                    string updatedPrompt = prompt.Insert(insertionIndex, $"\n{new_rule_index}.{rule_content_new}");
                    Trace.WriteLine("updatedPrompt = "+updatedPrompt);
                    write_prompt_file(updatedPrompt);
                }
                else
                {
                    Trace.WriteLine("error: insertionIndex not found in prompt.");
                    return false;
                }
                return true;
            }
            Trace.WriteLine("error: rule_database_matches not found");
            return false;
        }


        public static bool modify_category(string main_category_old, string sub_category_old, string main_category_new, 
            string sub_category_new, string example1, string example2)
        {
            Trace.WriteLine("【修改C】modify_category: main_category_old=" + main_category_old + ", sub_category_old=" + sub_category_old + ", main_category_new=" + main_category_new
    + ", sub_category_new=" + sub_category_new + ", example1=" + example1 + ", example2=" + example2);
            //预处理main_category_old，去掉多余序号
            string category_edit_pattern = @"\d\.\d\.?\s*(.*)";
            MatchCollection category_old_matches = Regex.Matches(main_category_old, category_edit_pattern);
            if (category_old_matches.Count > 0)
                main_category_old = category_old_matches[0].Groups[1].Value;
            Trace.WriteLine("main_category_old = " + main_category_old);
            //预处理main_category_new，去掉多余序号
            MatchCollection category_new_matches = Regex.Matches(main_category_new, category_edit_pattern);
            if (category_new_matches.Count > 0)
                main_category_new = category_new_matches[0].Groups[1].Value;
            Trace.WriteLine("main_category_new = " + main_category_new);
            //读取prompt
            string prompt = read_prompt_file();
            //匹配category_old
            string category_pattern = $@"(\d)\.(\d)\.\s*{main_category_old}\.{sub_category_old}(.*?)Example:(.*?)\n";
            MatchCollection matches = Regex.Matches(prompt, category_pattern);
            if (matches.Count > 0)
            {
                //提取序号信息
                string category_content_old = matches[0].Value;
                Trace.WriteLine("category_content_old = " + category_content_old);
                string index1 = matches[0].Groups[1].Value;
                string index2 = matches[0].Groups[2].Value;
                // 组装更新的prompt
                string category_content_new = index1+ "."+index2+". "+ main_category_new+"."+sub_category_new+ ". Example:"+example1+". "+example2+".\n";
                Trace.WriteLine("category_content_new = " + category_content_new);
                string updatedPrompt = prompt.Replace(category_content_old, category_content_new);
                Trace.WriteLine("updatedPrompt = " + updatedPrompt);
                write_prompt_file(updatedPrompt);
                return true;
            }
            else
            {
                Trace.WriteLine("error: 没有找到匹配的main_category_old.sub_category_old");
            }
            return false;
        }

        public static string RemoveQuotes(string str)
        {
            if (str.StartsWith("\"") || str.StartsWith("\'"))
                str = str.Substring(1);
            if (str.EndsWith("\"") || str.EndsWith("\'"))
                str = str.Substring(0, str.Length - 1);
            return str;

        }

        public static bool add_category(string main_category, string sub_category, string example1, string example2)
        {
            //去掉开头结尾的引号（gpt有时格式不好）
            main_category = RemoveQuotes(main_category);
            sub_category = RemoveQuotes(sub_category);
            example1 = RemoveQuotes(example1);
            example2 = RemoveQuotes(example2);
            //开始修改
            Trace.WriteLine("【修改D】add_category: main_category=" + main_category + ", sub_category=" + sub_category + ", example1=" + example1 + ", example2=" + example2);
            string prompt = read_prompt_file();
            string category_pattern = $@"(\d)\.(\d)\.\s*{main_category}\.(.*?)Example:(.*?)\n";
            MatchCollection matches = Regex.Matches(prompt, category_pattern);
            //case1 这个main_category已经有sub_category
            if (matches.Count > 0)
            {
                Trace.WriteLine("当前main_category已有sub_category个数:" + matches.Count.ToString());
                Match lastMatch = matches[matches.Count - 1];
                int insertionIndex = lastMatch.Index + lastMatch.Length;
                string last_index1 = lastMatch.Groups[1].Value;
                string last_index2 = lastMatch.Groups[2].Value;
                // 组装插入的新文本
                string new_index1 = last_index1;
                int new_index2_int = int.Parse(last_index2);
                string new_index2 = (new_index2_int + 1).ToString();
                string new_text = new_index1+"."+new_index2+". "+main_category+"."+sub_category+ ". Example: "+ example1+". "+example2+".\n";
                Trace.WriteLine("new_text = " + new_text);
                string updated_prompt = prompt.Insert(insertionIndex, new_text);
                Trace.WriteLine("updated_prompt = "+ updated_prompt);
                write_prompt_file(updated_prompt);
                return true;
            }//case2 这个main_category还没有sub_category，一定是4.logical_reasoning
            else if(main_category == "logical_reasoning")
            {
                //找到text_creation类的末尾，插入4.logical_reasoning
                string text_creation_pattern = $@"(\d)\.(\d)\.\s*text_creation\.(.*?)Example:(.*?)\n";
                MatchCollection text_creation_matches = Regex.Matches(prompt, text_creation_pattern);
                if(text_creation_matches.Count > 0)
                {
                    Match lastMatch = text_creation_matches[text_creation_matches.Count - 1];
                    int insertionIndex = lastMatch.Index + lastMatch.Length;
                    // 组装插入的新文本
                    string new_text = "4.1. "+ main_category + "." + sub_category + ". Example: " + example1 + ". " + example2 + ".\n";
                    Trace.WriteLine("new_text = " + new_text);
                    string updated_prompt = prompt.Insert(insertionIndex, new_text);
                    Trace.WriteLine("updated_prompt = " + updated_prompt);
                    write_prompt_file(updated_prompt);
                    return true;
                }
                else
                {
                    Trace.WriteLine("error: 插入4.logical_reasoning子类时，text_creation类未匹配成功！");
                    return false;
                }
            }
            Trace.WriteLine("error: 没有成功找到匹配的main_category！");
            return false;
        }

        /// <summary>
        /// 读取prompt的[0]["content"]部分
        /// </summary>
        /// <returns></returns>
        public static string read_prompt_file()
        {
            JArray prompt_messages = (JArray)Utils.read_json(prompt1EvolvedFilePath1);
            if (prompt_messages != null && prompt_messages[0] != null && prompt_messages[0]["content"] != null)
            {
                String system_str = prompt_messages[0]["content"].ToString();
                return system_str;
            }
            else
            {
                Trace.WriteLine("error:PromptEvolvement时读取prompt1_evolved.json失败，没有找到 prompt_messages[0][\"content\"]！");
                return "";
            }
        }

        /// <summary>
        /// 覆盖改写prompt的[0]["content"]部分
        /// </summary>
        /// <returns></returns>
        public static void write_prompt_file(string new_system_str)
        {
            JArray prompt_messages = (JArray)Utils.read_json(prompt1EvolvedFilePath1);
            if (prompt_messages != null && prompt_messages[0] != null && prompt_messages[0]["content"] != null)
            {
                prompt_messages[0]["content"] = new_system_str;
                Utils.write_json(prompt1EvolvedFilePath1, prompt_messages);
                Trace.WriteLine("进化后的prompt成功写入json文件");
            }
            else
            {
                Trace.WriteLine("error:PromptEvolvement时读取prompt1_evolved.json失败，没有找到 prompt_messages[0][\"content\"]！");
            }
            return;
        }
    }
}
