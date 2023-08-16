using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents {
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;
    using System.Collections.Generic;
    using System.IO;

    public static class TaskRepository {
        private readonly static string _jsonFilePath = Path.Combine(Utils.log_dir, "database.json");


        public static void init() {
            if (!File.Exists(_jsonFilePath)) {
                Utils.write_json(_jsonFilePath, new JArray());
            }
        }

        public static bool AddTask(string taskName, string taskRootPath) {
            var tasks = GetAllTasks();
            // 不允许不同任务重名
            foreach (TaskItem task_item in tasks) {
                if (taskName.Equals(task_item.Name) && !taskRootPath.Equals(task_item.RootPath)) return false;
            }
            // 只是更新任务内容
            foreach (TaskItem task_item in tasks) {
                if (taskName.Equals(task_item.Name) && taskRootPath.Equals(task_item.RootPath)) return true;
            }
            // 任务重命名
            foreach (TaskItem task_item in tasks) {
                if (!taskName.Equals(task_item.Name) && taskRootPath.Equals(task_item.RootPath)) {
                    task_item.Name = taskName;
                    SaveTasks(tasks);
                    return true;
                }
            }
            tasks.Add(new TaskItem { Name = taskName, RootPath = taskRootPath });
            SaveTasks(tasks);
            return true;
        }

        public static List<TaskItem> GetAllTasks() {
            init();
            if (File.Exists(_jsonFilePath)) {
                string jsonContent = File.ReadAllText(_jsonFilePath);
                return JsonConvert.DeserializeObject<List<TaskItem>>(jsonContent).OrderBy(task => task.Name).ToList();
            }
            return new List<TaskItem>();
        }

        private static void SaveTasks(List<TaskItem> tasks) {
            string jsonContent = JsonConvert.SerializeObject(tasks, Formatting.Indented);
            File.WriteAllText(_jsonFilePath, jsonContent);
        }

        public static void DeleteTask(string taskName) {
            var tasks = GetAllTasks();
            var taskToRemove = tasks.FirstOrDefault(t => t.Name == taskName);
            if (taskToRemove != null) {
                tasks.Remove(taskToRemove);
                SaveTasks(tasks);
            }
        }
        public static string GetTaskPath(string taskName) {
            var tasks = GetAllTasks();
            foreach (var task in tasks) {
                if (task.Name == taskName) return task.RootPath;
            }
            return "";
        }
    }

    public class TaskItem {
        public string Name { get; set; }
        public string RootPath { get; set; }
    }
}
