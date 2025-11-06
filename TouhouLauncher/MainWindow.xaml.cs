using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TouhouLauncher
{
    public partial class MainWindow : Window
    {
        private readonly string saveFile;
        public ObservableCollection<GameEntry> Games { get; set; }
        private Point _startPoint;
        private DragAdorner _dragAdorner;
        private AdornerLayer _adornerLayer;
        private GameEntry _draggedItem;
        private ScrollViewer _scrollViewer;

        public MainWindow()
        {
            InitializeComponent();

            Games = new ObservableCollection<GameEntry>();

            var folder = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TouhouLauncher");
            Directory.CreateDirectory(folder);
            saveFile = System.IO.Path.Combine(folder, "games.json");

            LoadGames();
            GamesGrid.ItemsSource = Games;
        }

        private void LoadGames()
        {
            try
            {
                if (File.Exists(saveFile))
                {
                    var json = File.ReadAllText(saveFile);
                    var data = JsonSerializer.Deserialize<GameEntry[]>(json);
                    if (data != null)
                    {
                        Games.Clear();
                        foreach (var g in data) Games.Add(g);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading: " + ex.Message);
            }
        }

        private void SaveGames()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(saveFile, JsonSerializer.Serialize(Games, options));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving: " + ex.Message);
            }
        }

        private void Scan_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select Touhou root folder (where Touhou 6–20 folders are located)"
            };

            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                string root = dlg.SelectedPath;
                var dirs = Directory.GetDirectories(root)
                    .Where(d => System.IO.Path.GetFileName(d).StartsWith("Touhou", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(d => d);

                foreach (var d in dirs)
                {
                    if (!Games.Any(g => string.Equals(g.Path, d, StringComparison.OrdinalIgnoreCase)))
                    {
                        Games.Add(new GameEntry { Name = System.IO.Path.GetFileName(d), Path = d });
                    }
                }
                SaveGames();
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new System.Windows.Forms.FolderBrowserDialog();
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                string name = System.IO.Path.GetFileName(dlg.SelectedPath);
                Games.Add(new GameEntry { Name = name, Path = dlg.SelectedPath });
                SaveGames();
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            GamesGrid.Items.Refresh();
        }

        private void GamesGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (GamesGrid.SelectedItem is GameEntry g)
                Launch(g);
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (GamesGrid.SelectedItem is GameEntry g && Directory.Exists(g.Path))
            {
                Process.Start("explorer.exe", $"\"{g.Path}\"");
            }
        }

        private void Launch(GameEntry g)
        {
            try
            {
                string exe = null;

                // If already saved, try using it
                if (!string.IsNullOrWhiteSpace(g.ExeFile))
                {
                    string full = System.IO.Path.Combine(g.Path, g.ExeFile);
                    if (File.Exists(full))
                        exe = full;
                }

                // Otherwise, scan for .exe files in the folder
                if (exe == null)
                {
                    var exes = Directory.GetFiles(g.Path, "*.exe", SearchOption.TopDirectoryOnly);
                    if (exes.Length == 1)
                    {
                        // Only one exe found → use it automatically
                        exe = exes[0];
                        g.ExeFile = System.IO.Path.GetFileName(exe);
                        SaveGames();
                    }
                    else if (exes.Length > 1)
                    {
                        // Multiple exe files → ask user to choose one
                        var ofd = new OpenFileDialog
                        {
                            InitialDirectory = g.Path,
                            Filter = "Executable files (*.exe)|*.exe",
                            Title = "Select the main game executable"
                        };

                        if (ofd.ShowDialog() == true)
                        {
                            g.ExeFile = System.IO.Path.GetFileName(ofd.FileName);
                            exe = ofd.FileName;
                            SaveGames();
                        }
                    }
                    else
                    {
                        // No exe found at all
                        MessageBox.Show("No .exe file found in this folder.");
                        return;
                    }
                }

                // Launch the selected .exe
                if (exe != null)
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = exe,
                        WorkingDirectory = System.IO.Path.GetDirectoryName(exe),
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error launching game: " + ex.Message);
            }
        }
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (GamesGrid.SelectedItem is GameEntry g)
            {
                var confirm = MessageBox.Show(
                    $"Are you sure you want to remove \"{g.Name}\" from the list?",
                    "Confirm Delete",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirm == MessageBoxResult.Yes)
                {
                    Games.Remove(g);
                    SaveGames();
                }
            }
            else
            {
                MessageBox.Show("Please select a game to delete first.");
            }
        }
        private void PlayMenu_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as MenuItem)?.DataContext is GameEntry g)
                Launch(g);
        }

        private void OpenFolderMenu_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as MenuItem)?.DataContext is GameEntry g)
                if (Directory.Exists(g.Path))
                    Process.Start("explorer.exe", $"\"{g.Path}\"");
        }

        private void ChangeExeMenu_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as MenuItem)?.DataContext is GameEntry g)
            {
                var ofd = new Microsoft.Win32.OpenFileDialog
                {
                    InitialDirectory = g.Path,
                    Filter = "Executable files|*.exe"
                };
                if (ofd.ShowDialog() == true)
                {
                    g.ExeFile = System.IO.Path.GetFileName(ofd.FileName);
                    SaveGames();
                    System.Windows.MessageBox.Show($"Updated EXE for {g.Name}!");
                }
            }
        }

        private void DeleteMenu_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as MenuItem)?.DataContext is GameEntry g)
            {
                if (System.Windows.MessageBox.Show($"Delete '{g.Name}' from launcher?",
                                                   "Confirm",
                                                   MessageBoxButton.YesNo,
                                                   MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    Games.Remove(g);
                    SaveGames();
                }
            }
        }
        private void GamesGrid_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _startPoint = e.GetPosition(null);
        }

        private void GamesGrid_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
                return;

            Point mousePos = e.GetPosition(null);
            Vector diff = _startPoint - mousePos;
            if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            var listView = sender as ListView;
            var listViewItem = FindAncestor<ListViewItem>((DependencyObject)e.OriginalSource);
            if (listViewItem == null) return;

            _draggedItem = (GameEntry)listView.ItemContainerGenerator.ItemFromContainer(listViewItem);
            if (_draggedItem == null) return;

            // Create adorner
            var brush = new VisualBrush(listViewItem);
            var rect = new Rectangle
            {
                Width = listViewItem.ActualWidth,
                Height = listViewItem.ActualHeight,
                Fill = brush,
                Opacity = 0.6,
                IsHitTestVisible = false
            };

            _adornerLayer = AdornerLayer.GetAdornerLayer(listView);
            _dragAdorner = new DragAdorner(listView, rect);
            _adornerLayer.Add(_dragAdorner);

            DragDrop.DoDragDrop(listViewItem, _draggedItem, DragDropEffects.Move);

            // Cleanup
            if (_dragAdorner != null)
            {
                _adornerLayer.Remove(_dragAdorner);
                _dragAdorner = null;
            }
        }

        private void GamesGrid_DragOver(object sender, DragEventArgs e)
        {
            if (_dragAdorner != null)
            {
                Point pos = e.GetPosition(GamesGrid);
                _dragAdorner.SetPosition(pos.X - 80, pos.Y - 110); // half card size offset
            }

            // Auto-scroll
            var scrollViewer = GetScrollViewer(GamesGrid);
            if (scrollViewer != null)
            {
                Point pos = e.GetPosition(scrollViewer);
                double tolerance = 60; // how close to edge before scrolling
                double offset = 20; // how much to scroll per event

                if (pos.Y < tolerance)
                {
                    scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset - offset);
                }
                else if (pos.Y > scrollViewer.ViewportHeight - tolerance)
                {
                    scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset + offset);
                }
            }
        }


        private void GamesGrid_Drop(object sender, DragEventArgs e)
        {
            if (!(e.Data.GetData(typeof(GameEntry)) is GameEntry droppedData)) return;
            if (_draggedItem == null || droppedData != _draggedItem) return;

            Point point = e.GetPosition(GamesGrid);
            var target = GetElementAtPoint<ListViewItem>(GamesGrid, point);
            if (target == null) return;

            var targetData = (GameEntry)GamesGrid.ItemContainerGenerator.ItemFromContainer(target);
            if (targetData == null || ReferenceEquals(droppedData, targetData)) return;

            int removedIdx = Games.IndexOf(droppedData);
            int targetIdx = Games.IndexOf(targetData);

            if (removedIdx < targetIdx)
            {
                Games.Insert(targetIdx + 1, droppedData);
                Games.RemoveAt(removedIdx);
            }
            else
            {
                int removeIdx = removedIdx + 1;
                if (Games.Count + 1 > removeIdx)
                    Games.RemoveAt(removeIdx - 1);
                Games.Insert(targetIdx, droppedData);
            }

            GamesGrid.SelectedItem = droppedData;
            SaveGames();
        }
        // Find an ancestor of a specific type in the visual tree
        private static T FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T correctlyTyped)
                    return correctlyTyped;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        // Get the first element of a specific type under a point
        private static T GetElementAtPoint<T>(UIElement reference, Point point) where T : UIElement
        {
            HitTestResult result = VisualTreeHelper.HitTest(reference, point);
            if (result == null) return null;
            return FindAncestor<T>(result.VisualHit);
        }
        private static ScrollViewer GetScrollViewer(DependencyObject o)
        {
            if (o is ScrollViewer viewer) return viewer;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++)
            {
                var child = VisualTreeHelper.GetChild(o, i);
                var result = GetScrollViewer(child);
                if (result != null) return result;
            }
            return null;
        }

    }
}
