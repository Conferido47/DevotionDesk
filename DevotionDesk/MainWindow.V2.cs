using DevotionDesk.Core.Pdf;
using DevotionDesk.Core.Scripture;
using DevotionDesk.Core.Storage;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DevotionDesk
{
    public partial class MainWindow
    {
        private int _lastStudyPageRequested;
        private string? _lastStudyPdfRequested;

        private void ApplyPersistedLayout()
        {
            try
            {
                if (SidebarColumn != null && _settings.SidebarWidth >= 180)
                    SidebarColumn.Width = new GridLength(_settings.SidebarWidth);

                if (BibleColumn != null && _settings.BiblePaneWidth >= 280)
                    BibleColumn.Width = new GridLength(_settings.BiblePaneWidth);

                SetSidebarCollapsed(_settings.SidebarCollapsed, persist: false);

                _notesOpen = _settings.NotesDrawerOpen;
                if (NotesDrawer != null)
                    NotesDrawer.Visibility = _notesOpen ? Visibility.Visible : Visibility.Collapsed;
            }
            catch
            {
                // ignore layout restore issues
            }
        }

        private void CaptureLayoutIntoSettings()
        {
            try
            {
                if (SidebarColumn != null && SidebarColumn.ActualWidth > 40)
                    _settings.SidebarWidth = SidebarColumn.ActualWidth;
                if (BibleColumn != null && BibleColumn.ActualWidth > 40)
                    _settings.BiblePaneWidth = BibleColumn.ActualWidth;
                _settings.NotesDrawerOpen = _notesOpen;
                _settings.BibleFontSize = _bibleFontSize;
            }
            catch
            {
                // ignore
            }
        }

        private void PrepareBiblePassageRestore()
        {
            if (string.IsNullOrWhiteSpace(_settings.LastBibleBook))
                return;

            var bookOpt = BookCombo?.Items.OfType<BibleBookOption>()
                .FirstOrDefault(o => string.Equals(o.Name, _settings.LastBibleBook, StringComparison.OrdinalIgnoreCase));
            if (bookOpt == null)
                return;

            _suppressBookChange = true;
            BookCombo!.SelectedItem = bookOpt;
            _suppressBookChange = false;

            if (_bibleChapterCounts.TryGetValue(bookOpt.Name, out var chapterCount))
            {
                var chapter = Math.Max(1, Math.Min(chapterCount, _settings.LastBibleChapter));
                _suppressChapterChange = true;
                ChapterCombo.ItemsSource = Enumerable.Range(1, chapterCount).ToList();
                ChapterCombo.SelectedItem = chapter;
                _suppressChapterChange = false;
            }

            _pendingVerseStart = _settings.LastBibleVerseStart;
            _pendingVerseEnd = _settings.LastBibleVerseEnd;
        }

        private void PersistBiblePassage()
        {
            try
            {
                if (BookCombo?.SelectedItem is BibleBookOption book)
                    _settings.LastBibleBook = book.Name;
                if (ChapterCombo?.SelectedItem is int chapter)
                    _settings.LastBibleChapter = chapter;
                if (VerseStartCombo?.SelectedItem is int start)
                    _settings.LastBibleVerseStart = start;
                if (VerseEndCombo?.SelectedItem is int end)
                    _settings.LastBibleVerseEnd = end;
                SaveSettings();
            }
            catch
            {
                // ignore
            }
        }

        private void LoadBookmarksIntoUi()
        {
            _bookmarks.Clear();
            if (_studyStore == null)
                return;

            foreach (var item in _studyStore.LoadBookmarks())
                _bookmarks.Add(item);
        }

        private void SetSidebarCollapsed(bool collapsed, bool persist)
        {
            _settings.SidebarCollapsed = collapsed;
            if (SidebarPane != null)
                SidebarPane.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            if (SidebarSplitter != null)
                SidebarSplitter.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            if (SidebarColumn != null)
                SidebarColumn.Width = collapsed ? new GridLength(0) : new GridLength(Math.Max(200, _settings.SidebarWidth));
            if (SidebarSplitterColumn != null)
                SidebarSplitterColumn.Width = collapsed ? new GridLength(0) : new GridLength(6);

            if (persist)
                SaveSettings();
        }

        private void SidebarToggleButton_Click(object sender, RoutedEventArgs e)
            => SetSidebarCollapsed(!_settings.SidebarCollapsed, persist: true);

        private void MainWindow_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = HasPdfDrop(e) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void MainWindow_Drop(object sender, DragEventArgs e)
        {
            if (!HasPdfDrop(e))
                return;

            var files = (string[])e.Data.GetData(DataFormats.FileDrop)!;
            ImportPdfFiles(files);
        }

        private static bool HasPdfDrop(DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
                return false;
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            return files != null && files.Any(f => string.Equals(Path.GetExtension(f), ".pdf", StringComparison.OrdinalIgnoreCase));
        }

        private void ImportPdfFiles(IEnumerable<string> files)
        {
            try
            {
                var addedAny = false;
                foreach (var src in files)
                {
                    if (string.IsNullOrWhiteSpace(src) || !File.Exists(src))
                        continue;
                    if (!string.Equals(Path.GetExtension(src), ".pdf", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var dest = Path.Combine(_devotionalsFolder, Path.GetFileName(src));
                    dest = GetAvailablePath(dest);
                    File.Copy(src, dest, overwrite: false);
                    addedAny = true;
                }

                if (!addedAny)
                    return;

                LoadPdfList();
                ApplySort(SortCombo?.SelectedIndex ?? 0);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Import PDFs", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                ShowQuickJump();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.B && Keyboard.Modifiers == ModifierKeys.Control)
            {
                SetSidebarCollapsed(!_settings.SidebarCollapsed, persist: true);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape && QuickJumpOverlay?.Visibility == Visibility.Visible)
            {
                HideQuickJump();
                e.Handled = true;
                return;
            }

            if (Keyboard.Modifiers != ModifierKeys.None)
                return;

            if (e.Key is not (Key.Left or Key.Right))
                return;

            if (IsTextInputFocused())
                return;

            if (PdfWebView?.Visibility != Visibility.Visible)
                return;

            e.Handled = true;
            if (e.Key == Key.Left)
                _ = PdfExecuteAsync("window.ddApi && window.ddApi.prevPage && window.ddApi.prevPage()");
            else
                _ = PdfExecuteAsync("window.ddApi && window.ddApi.nextPage && window.ddApi.nextPage()");
        }

        private static bool IsTextInputFocused()
        {
            var focused = Keyboard.FocusedElement as DependencyObject;
            while (focused != null)
            {
                if (focused is TextBox or PasswordBox or ComboBox or RichTextBox)
                    return true;
                focused = VisualTreeHelper.GetParent(focused);
            }

            return false;
        }

        private void ShowQuickJump()
        {
            if (QuickJumpOverlay == null || QuickJumpBox == null)
                return;

            QuickJumpOverlay.Visibility = Visibility.Visible;
            QuickJumpStatus.Text = string.Empty;
            QuickJumpBox.Text = string.Empty;
            QuickJumpBox.Focus();
        }

        private void HideQuickJump()
        {
            if (QuickJumpOverlay != null)
                QuickJumpOverlay.Visibility = Visibility.Collapsed;
        }

        private void QuickJumpOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
            => HideQuickJump();

        private void QuickJumpCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
            => e.Handled = true;

        private async void QuickJumpBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            e.Handled = true;
            var query = QuickJumpBox.Text ?? string.Empty;
            if (!QuickJumpParser.TryParse(query, out var reference))
            {
                QuickJumpStatus.Text = "Could not read that reference. Try rom 8:28 or gen 1:1-5.";
                return;
            }

            HideQuickJump();
            await NavigateToBibleReferenceAsync(reference.Book, reference.Chapter, reference.VerseStart, reference.HasVerse ? reference.VerseEnd : null);
        }

        private async void VerseChip_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not ScriptureReference reference)
                return;

            var start = reference.HasVerse ? reference.VerseStart : 1;
            var end = reference.HasVerse ? reference.VerseEnd : (int?)null;
            await NavigateToBibleReferenceAsync(reference.Book, reference.Chapter, start, end);

            if (!reference.HasVerse && VerseEndCombo?.Items.Count > 0)
            {
                _suppressVerseChange = true;
                VerseStartCombo.SelectedItem = VerseStartCombo.Items[0];
                VerseEndCombo.SelectedItem = VerseEndCombo.Items[VerseEndCombo.Items.Count - 1];
                _suppressVerseChange = false;
                UpdateDisplayedVerses();
                PersistBiblePassage();
            }
        }

        private async Task RefreshPdfChromeAsync()
        {
            try
            {
                await PdfExecuteAsync(@"
                    (() => {
                      const hide = () => {
                        ['toolbarViewer','toolbarContainer','secondaryToolbar','sidebarContainer'].forEach(id => {
                          const el = document.getElementById(id);
                          if (el) el.style.setProperty('display', 'none', 'important');
                        });
                        const viewer = document.getElementById('viewerContainer');
                        if (viewer) viewer.style.setProperty('top', '0', 'important');
                      };
                      hide();
                      if (window.ddApi && window.ddApi.getState) window.ddApi.getState();
                    })();
                ");

                await TryApplyPdfMetadataTitleAsync();
            }
            catch
            {
                // ignore
            }
        }

        private async Task TryApplyPdfMetadataTitleAsync()
        {
            if (string.IsNullOrWhiteSpace(_currentPdfFileName))
                return;
            if (_aliases.ContainsKey(_currentPdfFileName))
                return;

            var raw = await PdfEvalAsync("window.ddApi && window.ddApi.getDocumentTitle ? window.ddApi.getDocumentTitle() : ''");
            var title = UnwrapJsString(raw);
            if (!PdfTitleFormatter.IsUsableMetadataTitle(title, _currentPdfFileName))
                return;

            var item = _pdfItems.FirstOrDefault(p => string.Equals(p.FileName, _currentPdfFileName, StringComparison.OrdinalIgnoreCase));
            if (item != null)
                item.DisplayName = PdfTitleFormatter.CleanTitle(title!);
        }

        private async Task RefreshPageStudyContextAsync(int page)
        {
            if (page < 1 || string.IsNullOrWhiteSpace(_currentPdfFileName))
                return;

            if (_lastStudyPageRequested == page &&
                string.Equals(_lastStudyPdfRequested, _currentPdfFileName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _lastStudyPageRequested = page;
            _lastStudyPdfRequested = _currentPdfFileName;

            try
            {
                var raw = await PdfEvalAsync($"window.ddApi && window.ddApi.getPageText ? window.ddApi.getPageText({page}) : ''");
                var text = UnwrapJsString(raw) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(text))
                {
                    _lastStudyPageRequested = 0;
                    return;
                }

                var refs = ScriptureReferenceParser.FindAll(text);

                _verseChips.Clear();
                foreach (var r in refs.Take(12))
                    _verseChips.Add(r);

                if (VerseChipsList != null)
                    VerseChipsList.Visibility = _verseChips.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

                LoadNotesForCurrentPage();
            }
            catch
            {
                // ignore page study refresh failures
            }
        }

        private void ApplyDetectedPageText(int page, string text)
        {
            if (page > 0 && page != _currentPdfPage)
                return;

            var refs = ScriptureReferenceParser.FindAll(text);
            _verseChips.Clear();
            foreach (var r in refs.Take(12))
                _verseChips.Add(r);

            if (VerseChipsList != null)
                VerseChipsList.Visibility = _verseChips.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private static string? UnwrapJsString(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw == "null")
                return null;

            try
            {
                return JsonSerializer.Deserialize<string>(raw);
            }
            catch
            {
                return raw.Trim('"');
            }
        }

        private async void JumpToTodayButton_Click(object sender, RoutedEventArgs e)
        {
            if (PdfWebView?.Visibility != Visibility.Visible)
            {
                MessageBox.Show(this, "Open a dated devotional PDF first.", "Jump to Today", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                JumpToTodayButton.IsEnabled = false;
                var raw = await PdfEvalAsync("window.ddApi && window.ddApi.getAllPageTexts ? window.ddApi.getAllPageTexts() : []");
                var pages = DeserializeJsStringArray(raw);
                var today = DateTime.Today;
                var page = DateHeadingDetector.FindFirstPage(pages, today);
                if (page == null)
                {
                    MessageBox.Show(
                        this,
                        $"This PDF does not look like a dated daily devotional.\n\nNo heading for {today:MMMM d} was found.",
                        "Jump to Today",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                await PdfExecuteAsync($"window.ddApi && window.ddApi.setPage && window.ddApi.setPage({page.Value})");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not search this PDF for today's reading.\n\n" + ex.Message, "Jump to Today", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                JumpToTodayButton.IsEnabled = true;
            }
        }

        private static List<string> DeserializeJsStringArray(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw == "null")
                return new List<string>();

            try
            {
                return JsonSerializer.Deserialize<List<string>>(raw) ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        private void NotesToggleButton_Click(object sender, RoutedEventArgs e)
        {
            _notesOpen = !_notesOpen;
            if (NotesDrawer != null)
                NotesDrawer.Visibility = _notesOpen ? Visibility.Visible : Visibility.Collapsed;
            if (_notesOpen)
                LoadNotesForCurrentPage();
            SaveSettings();
        }

        private void LoadNotesForCurrentPage()
        {
            if (_studyStore == null || NotesTextBox == null)
                return;

            _suppressNotesSave = true;
            NotesTextBox.Text = _studyStore.LoadNote(_currentPdfFileName, Math.Max(1, _currentPdfPage));
            _suppressNotesSave = false;

            if (NotesHeaderText != null)
            {
                var label = string.IsNullOrWhiteSpace(_currentPdfFileName)
                    ? DateTime.Today.ToString("MMMM d")
                    : $"Study notes · page {_currentPdfPage}";
                NotesHeaderText.Text = label;
            }
        }

        private void SaveCurrentNotes()
        {
            if (_suppressNotesSave || _studyStore == null || NotesTextBox == null)
                return;

            _studyStore.SaveNote(_currentPdfFileName, Math.Max(1, _currentPdfPage), NotesTextBox.Text ?? string.Empty);
        }

        private void SaveNotesButton_Click(object sender, RoutedEventArgs e)
            => SaveCurrentNotes();

        private void NotesTextBox_LostFocus(object sender, RoutedEventArgs e)
            => SaveCurrentNotes();

        private void CopyVerseToNotesButton_Click(object sender, RoutedEventArgs e)
        {
            if (_studyStore == null)
                return;

            var snippet = BuildCurrentPassageMarkdown();
            if (string.IsNullOrWhiteSpace(snippet))
            {
                MessageBox.Show(this, "Open a Bible passage first.", "Copy verse", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (!_notesOpen)
            {
                _notesOpen = true;
                if (NotesDrawer != null)
                    NotesDrawer.Visibility = Visibility.Visible;
            }

            _studyStore.AppendToNote(_currentPdfFileName, Math.Max(1, _currentPdfPage), snippet);
            LoadNotesForCurrentPage();
        }

        private string BuildCurrentPassageMarkdown()
        {
            if (BookCombo?.SelectedItem is not BibleBookOption book || ChapterCombo?.SelectedItem is not int chapter)
                return string.Empty;
            if (VerseStartCombo?.SelectedItem is not int start || VerseEndCombo?.SelectedItem is not int end)
                return string.Empty;

            var verses = _currentChapterVerses
                .Where(v => v.VerseNumber >= start && v.VerseNumber <= end)
                .OrderBy(v => v.VerseNumber)
                .ToList();
            if (verses.Count == 0)
                return string.Empty;

            var reference = start == end ? $"{book.Name} {chapter}:{start}" : $"{book.Name} {chapter}:{start}-{end}";
            var text = string.Join(" ", verses.Select(v => v.Text?.Trim()).Where(t => !string.IsNullOrWhiteSpace(t)));
            return $"> **{reference}**  \n> {text}";
        }

        private void BookmarkPageButton_Click(object sender, RoutedEventArgs e)
            => AddPdfBookmark();

        private void BookmarkPassageButton_Click(object sender, RoutedEventArgs e)
            => AddBibleBookmark();

        private void AddBookmarkButton_Click(object sender, RoutedEventArgs e)
        {
            if (PdfWebView?.Visibility == Visibility.Visible && !string.IsNullOrWhiteSpace(_currentPdfFileName))
                AddPdfBookmark();
            else
                AddBibleBookmark();
        }

        private void AddPdfBookmark()
        {
            if (_studyStore == null || string.IsNullOrWhiteSpace(_currentPdfFileName) || _currentPdfPage < 1)
            {
                MessageBox.Show(this, "Open a PDF page to bookmark it.", "Bookmarks", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var item = _pdfItems.FirstOrDefault(p => string.Equals(p.FileName, _currentPdfFileName, StringComparison.OrdinalIgnoreCase));
            var title = $"{item?.DisplayName ?? _currentPdfFileName} · p. {_currentPdfPage}";
            _studyStore.AddBookmark(new BookmarkEntry
            {
                Kind = "pdf",
                Title = title,
                PdfFileName = _currentPdfFileName,
                Page = _currentPdfPage
            });
            LoadBookmarksIntoUi();
        }

        private void AddBibleBookmark()
        {
            if (_studyStore == null)
                return;
            if (BookCombo?.SelectedItem is not BibleBookOption book || ChapterCombo?.SelectedItem is not int chapter)
                return;
            if (VerseStartCombo?.SelectedItem is not int start || VerseEndCombo?.SelectedItem is not int end)
                return;

            var title = start == end ? $"{book.Name} {chapter}:{start}" : $"{book.Name} {chapter}:{start}-{end}";
            _studyStore.AddBookmark(new BookmarkEntry
            {
                Kind = "bible",
                Title = title,
                Book = book.Name,
                Chapter = chapter,
                VerseStart = start,
                VerseEnd = end
            });
            LoadBookmarksIntoUi();
        }

        private async void BookmarksListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
            => await OpenSelectedBookmarkAsync();

        private async void OpenBookmark_Click(object sender, RoutedEventArgs e)
            => await OpenSelectedBookmarkAsync();

        private void RemoveBookmark_Click(object sender, RoutedEventArgs e)
        {
            if (_studyStore == null || BookmarksListBox?.SelectedItem is not BookmarkEntry entry)
                return;

            _studyStore.RemoveBookmark(entry.Id);
            LoadBookmarksIntoUi();
        }

        private async Task OpenSelectedBookmarkAsync()
        {
            if (BookmarksListBox?.SelectedItem is not BookmarkEntry entry)
                return;

            if (string.Equals(entry.Kind, "pdf", StringComparison.OrdinalIgnoreCase))
            {
                var match = _pdfItems.FirstOrDefault(p => string.Equals(p.FileName, entry.PdfFileName, StringComparison.OrdinalIgnoreCase));
                if (match == null)
                    return;

                PdfListBox.SelectedItem = match;
                if (entry.Page > 0)
                    await PdfExecuteAsync($"window.ddApi && window.ddApi.setPage && window.ddApi.setPage({entry.Page})");
                return;
            }

            if (!string.IsNullOrWhiteSpace(entry.Book))
                await NavigateToBibleReferenceAsync(entry.Book, entry.Chapter, Math.Max(1, entry.VerseStart), entry.VerseEnd);
        }

        private void PassageViewToggle_Checked(object sender, RoutedEventArgs e)
            => ShowPassageView();

        private void SearchViewToggle_Checked(object sender, RoutedEventArgs e)
            => ShowSearchView();

        private void ShowPassageView()
        {
            if (PassageViewToggle != null) PassageViewToggle.IsChecked = true;
            if (SearchViewToggle != null) SearchViewToggle.IsChecked = false;
            if (BibleSearchPanel != null) BibleSearchPanel.Visibility = Visibility.Collapsed;
        }

        private void ShowSearchView()
        {
            if (SearchViewToggle != null) SearchViewToggle.IsChecked = true;
            if (PassageViewToggle != null) PassageViewToggle.IsChecked = false;
            if (BibleSearchPanel != null) BibleSearchPanel.Visibility = Visibility.Visible;
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            try { SaveCurrentNotes(); } catch { }
            try { PersistBiblePassage(); } catch { }
            try { SaveSettings(); } catch { }
        }
    }
}
