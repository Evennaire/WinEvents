using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TrackBar;

namespace WinEvents {
    public partial class Form4_TaskSelection : Form {

        public string SelectedTaskName { get; private set; }

        public Form4_TaskSelection() {
            InitializeComponent();
            refresh();
        }

        public void refresh() {
            List<TaskItem> tasks = TaskRepository.GetAllTasks();
            listBoxTasks.Items.Clear();
            foreach (TaskItem task in tasks) {
                listBoxTasks.Items.Add(task.Name);
            }
        }

        private void btnEdit_Click(object sender, EventArgs e) {
            // Set the selected task index and close the form
            if (listBoxTasks.SelectedItem != null) {
                SelectedTaskName = listBoxTasks.SelectedItem.ToString();
                Console.WriteLine("edit " + SelectedTaskName);
                DialogResult = DialogResult.No;
                Close();
            }
            
        }

        private void btnDelete_Click(object sender, EventArgs e) {
            SelectedTaskName = listBoxTasks.SelectedItem.ToString();
            Console.WriteLine("delete " + SelectedTaskName);
            TaskRepository.DeleteTask(SelectedTaskName);
            refresh();
        }

        private void btnRun_Click(object sender, EventArgs e) {
            //if (listBoxTasks.SelectedItem != null) {
            //    SelectedTaskName = listBoxTasks.SelectedItem.ToString();
            //    Console.WriteLine("run " + SelectedTaskName);
            //    DialogResult = DialogResult.Yes;
            //    Close();
            //}
            if (listBoxTasks.SelectedItem != null) {
                SelectedTaskName = listBoxTasks.SelectedItem.ToString();
                Console.WriteLine("edit-llm " + SelectedTaskName);
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
