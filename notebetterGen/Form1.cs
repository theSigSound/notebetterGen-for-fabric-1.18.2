using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Newtonsoft.Json;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace notebetterGen
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();

            string[] soundCategories = new string[]
            {
                "ambient", "block", "hostile", "master", "music",
                "neutral", "player", "record", "voice", "weather"
            };
            comboBox1.Items.AddRange(soundCategories);
            comboBox1.SelectedItem = "record";
            comboBox1.DropDownStyle = ComboBoxStyle.DropDown; 

            comboBox2.DropDownStyle = ComboBoxStyle.DropDown; 
            LoadBlockListToComboBox2();

            textBox1.Text = "minecraft:";    
            textBox4.Text = "3.0";           
            textBox5.Text = "1.0";           
            button1.Click += ButtonBrowse_Click;
            button2.Click += ButtonExecute_Click;
        }

        private void LoadBlockListToComboBox2()
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string blockListPath = Path.Combine(exeDir, "blocklist.json");
                if (File.Exists(blockListPath))
                {
                    string json = File.ReadAllText(blockListPath);
                    var blockList = JsonConvert.DeserializeObject<List<string>>(json);
                    if (blockList != null && blockList.Count > 0)
                    {
                        comboBox2.Items.Clear();
                        comboBox2.Items.AddRange(blockList.ToArray());
                        comboBox2.SelectedIndex = 0;
                    }
                }
                else
                {
                    comboBox2.Items.Clear();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("blocklist.jsonの読み込み中にエラーが発生しました:\n" + ex.Message,
                    "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public class SoundMapping
        {
            public string block { get; set; }
            public SoundConfig sound { get; set; }
        }
        public class SoundConfig
        {
            public string sound { get; set; }
            public double volume { get; set; }
            public double pitch { get; set; }
        }
        public class NotebetterConfig
        {
            public List<SoundMapping> mappings { get; set; } = new List<SoundMapping>();
        }
        public class SoundEntry
        {
            public string category { get; set; }
            public bool replace { get; set; } = false;
            public List<string> sounds { get; set; }
        }
        private bool ContainsWhitespace(string text)
        {
            return Regex.IsMatch(text, @"\s");
        }
        private bool IsValidMinecraftSoundName(string name)
        {
            if (!name.StartsWith("minecraft:"))
                return false;
            string remain = name.Substring("minecraft:".Length);
            if (string.IsNullOrEmpty(remain))
                return false;
            if (ContainsWhitespace(remain))
                return false;
            return true;
        }
        private bool IsValidMinecraftBlockName(string name)
        {
            if (name.StartsWith("minecraft:"))
            {
                string remain = name.Substring("minecraft:".Length);
                if (string.IsNullOrEmpty(remain) || ContainsWhitespace(remain))
                    return false;
            }
            else
            {
                if (string.IsNullOrEmpty(name) || ContainsWhitespace(name))
                    return false;
            }
            return true;
        }
        private void ButtonBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                    textBox3.Text = dlg.SelectedPath;
            }
        }
        private void ButtonExecute_Click(object sender, EventArgs e)
        {
            try
            {
                string outputDir = textBox3.Text.Trim();
                if (!Directory.Exists(outputDir))
                {
                    MessageBox.Show("出力先フォルダが存在しません。", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string soundName = textBox1.Text.Trim();  // サウンド名はtextBox1
                string blockName = comboBox2.Text.Trim(); // ブロック名はcomboBox2に置換
                string volumeStr = textBox4.Text.Trim();
                string pitchStr = textBox5.Text.Trim();
                string category = comboBox1.Text.Trim();
                string oggNameRaw = textBox6.Text.Trim();

                if (ContainsWhitespace(soundName) || ContainsWhitespace(blockName)
                    || ContainsWhitespace(volumeStr) || ContainsWhitespace(pitchStr)
                    || ContainsWhitespace(category) || ContainsWhitespace(oggNameRaw))
                {
                    MessageBox.Show("サウンド名、ブロック名、Volume、Pitch、カテゴリ、oggファイル名とファイルパスのいずれかに空白文字が含まれています。空白は許可されていません。",
                        "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                bool soundNameValid = IsValidMinecraftSoundName(soundName);
                bool blockNameValid = IsValidMinecraftBlockName(blockName);
                if (!soundNameValid || !blockNameValid)
                {
                    MessageBox.Show("サウンド名は 'minecraft:' に続く有効な名前で、ブロック名は 'minecraft:' のみのような不正な形式は許可されません。",
                        "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (!double.TryParse(volumeStr, out double volume))
                {
                    volume = 3.0;
                }
                if (!double.TryParse(pitchStr, out double pitch))
                {
                    pitch = 1.0;
                }
                if (string.IsNullOrEmpty(oggNameRaw))
                {
                    MessageBox.Show("oggファイル名を入力してください。", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                string oggName = Path.ChangeExtension(oggNameRaw, null);

                bool configSaved = SaveNotebetterFabricConfig(outputDir, soundName, blockName, volume, pitch);
                if (!configSaved)
                    return;
                bool soundsSaved = SaveSoundsJson(outputDir, soundName, category, oggName);
                if (!soundsSaved)
                    return;
                MessageBox.Show("保存が完了しました。", "完了", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("エラーが発生しました: " + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private bool SaveNotebetterFabricConfig(string dir, string soundName, string blockName, double volume, double pitch)
        {
            string path = Path.Combine(dir, "notebetterfabric.json");
            NotebetterConfig config;
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                config = JsonConvert.DeserializeObject<NotebetterConfig>(json) ?? new NotebetterConfig();
            }
            else
            {
                config = new NotebetterConfig();
            }
            var newMapping = new SoundMapping
            {
                block = blockName,
                sound = new SoundConfig
                {
                    sound = soundName,
                    volume = volume,
                    pitch = pitch
                }
            };
            bool blockExists = config.mappings.Any(m => m.block == newMapping.block);
            bool soundExists = config.mappings.Any(m => m.sound.sound == newMapping.sound.sound);
            if (blockExists ^ soundExists)
            {
                MessageBox.Show("ブロック名かサウンド名が片方重複しています。両方を揃えるか、完全に新規で入力してください。",
                    "警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            else if (blockExists && soundExists)
            {
                int idx = config.mappings.FindIndex(m => m.block == blockName && m.sound.sound == soundName);
                config.mappings[idx] = newMapping;
            }
            else
            {
                config.mappings.Insert(0, newMapping);
            }
            File.WriteAllText(path, JsonConvert.SerializeObject(config, Formatting.Indented));
            return true;
        }
        private bool SaveSoundsJson(string dir, string soundName, string category, string oggName)
        {
            string path = Path.Combine(dir, "sounds.json");
            Dictionary<string, SoundEntry> soundEntries;
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                soundEntries = JsonConvert.DeserializeObject<Dictionary<string, SoundEntry>>(json) ?? new Dictionary<string, SoundEntry>();
            }
            else
            {
                soundEntries = new Dictionary<string, SoundEntry>();
            }
            string key = soundName.Substring("minecraft:".Length);
            soundEntries[key] = new SoundEntry
            {
                category = category,
                replace = false,
                sounds = new List<string> { oggName }
            };
            File.WriteAllText(path, JsonConvert.SerializeObject(soundEntries, Formatting.Indented));
            return true;
        }
    }
}
