using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AiHelper.Properties;
using Newtonsoft.Json;
using Timer = System.Timers.Timer;

namespace AiHelper;

/// <summary>
///     Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow
{
    private string _apiKey = "";
    private string _currentSuggestion = "";
    private readonly Timer _debounceTimer;
    private bool _isLoading;

    public MainWindow()
    {
        InitializeComponent();
        Console.OutputEncoding = Encoding.UTF8;
        _debounceTimer = new Timer(1000); // 1秒防抖
        _debounceTimer.Elapsed += OnDebounceElapsed;
        _debounceTimer.AutoReset = false;

        LoadApiKey();

        EditorScrollViewer.ScrollChanged += EditorScrollViewer_ScrollChanged;
        
    }

    private void SaveApiKeyButton_Click(object sender, RoutedEventArgs e)
    {
        _apiKey = ApiKeyBox.Password;
        Settings.Default.ApiKey = _apiKey;
        Settings.Default.Save();
        UpdateStatus("API Key 已保存", Brushes.Green);
        Console.WriteLine($"API Key 已保存，长度: {_apiKey.Length} 字符");

        var timer = new Timer(2000);
        timer.Elapsed += (s, args) =>
        {
            Dispatcher.Invoke(() => UpdateStatus("就绪", Brushes.Green));
            timer.Stop();
        };
        timer.Start();
    }

    private void LoadApiKey()
    {
        _apiKey = Settings.Default.ApiKey;
        if (!string.IsNullOrEmpty(_apiKey))
        {
            ApiKeyBox.Password = _apiKey;
            Console.WriteLine($"已加载API Key，长度: {_apiKey.Length} 字符");
        }
    }

    private void EditorBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ClearSuggestion();

        _debounceTimer.Stop();
        _debounceTimer.Start();
    }

    private async void OnDebounceElapsed(object? sender, ElapsedEventArgs e)
    {
        await Dispatcher.Invoke(async () => { await RequestCompletion(); });
    }

    private async Task RequestCompletion()
    {
        if (string.IsNullOrEmpty(_apiKey))
        {
            UpdateStatus("请先设置API Key", Brushes.Orange);
            Console.WriteLine("错误: 请先设置API Key");
            return;
        }

        if (_isLoading)
        {
            Console.WriteLine("请求正在进行中，跳过新请求");
            return;
        }

        var text = EditorBox.Text;
        var cursorPosition = EditorBox.CaretIndex;

        if (text.Length < 2)
        {
            Console.WriteLine("文本太短，跳过补全");
            return;
        }

        var prefix = text.Substring(0, cursorPosition);

        if (string.IsNullOrWhiteSpace(prefix))
        {
            Console.WriteLine("前缀为空，跳过补全");
            return;
        }

        _isLoading = true;
        UpdateStatus("AI 思考中...", Brushes.Orange);
        Console.WriteLine("======= 开始请求补全 =======");
        Console.WriteLine($"文本总长度: {text.Length}");
        Console.WriteLine($"光标位置: {cursorPosition}");
        Console.WriteLine($"前缀内容: \"{prefix}\"");
        Console.WriteLine("========================");

        try
        {
            var completion = await CallDeepSeekAPI(prefix, "");
            if (!string.IsNullOrEmpty(completion))
            {
                _currentSuggestion = completion;
                ShowSuggestion(completion, cursorPosition);
                UpdateStatus("建议已生成 (按Tab接受)", Brushes.Blue);

                Console.WriteLine("======= 补全结果 =======");
                Console.WriteLine($"建议内容: \"{completion}\"");
                Console.WriteLine("========================");
            }
            else
            {
                UpdateStatus("就绪", Brushes.Green);
                Console.WriteLine("======= 补全结果为空 =======");
            }
        }
        catch (Exception ex)
        {
            UpdateStatus($"补全失败: {ex.Message}", Brushes.Red);

            Console.WriteLine("======= 补全失败 =======");
            Console.WriteLine($"错误信息: {ex.Message}");
            Console.WriteLine($"堆栈跟踪: {ex.StackTrace}");
            Console.WriteLine("========================");

            var timer = new Timer(3000);
            timer.Elapsed += (s, args) =>
            {
                Dispatcher.Invoke(() => UpdateStatus("就绪", Brushes.Green));
                timer.Stop();
            };
            timer.Start();
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task<string> CallDeepSeekAPI(string prefix, string suffix)
    {
        using (var client = new HttpClient())
        {
            var url = "https://api.deepseek.com/beta/completions";

            var requestBody = new
            {
                model = "deepseek-chat",
                prompt = prefix,
                max_tokens = 30,
                temperature = 0.3,
                stop = new[] { "\n", "。", "！", "？", ";", ".", "!", "?" }
            };

            var json = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            Console.WriteLine($"发送请求到: {url}");
            Console.WriteLine($"请求体: {json}");
            Console.WriteLine($"API Key 长度: {_apiKey.Length}");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _apiKey);

            var response = await client.PostAsync(url, content);

            Console.WriteLine($"响应状态: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseString = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"响应内容: {responseString}");

                var responseData = JsonConvert.DeserializeObject<dynamic>(responseString);

                if (responseData?.choices != null && responseData.choices.Count > 0)
                    return responseData.choices[0].text?.ToString() ?? "";
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"错误响应: {errorContent}");
                throw new Exception($"API错误: {response.StatusCode}, {errorContent}");
            }

            return "";
        }
    }

    private void ShowSuggestion(string suggestion, int cursorPosition)
    {
        if (!string.IsNullOrEmpty(suggestion))
        {
            var fullSuggestion = EditorBox.Text.Substring(0, cursorPosition) + suggestion;

            SuggestionBox.Text = fullSuggestion;

            SuggestionBox.Visibility = Visibility.Visible;
        }
    }

    private void ClearSuggestion()
    {
        _currentSuggestion = "";
        SuggestionBox.Visibility = Visibility.Collapsed;
        SuggestionBox.Text = "";
    }

    private void UpdateStatus(string message, SolidColorBrush color)
    {
        StatusText.Text = message;
        StatusText.Foreground = color;
    }

    private void EditorBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // 处理Tab键接受建议
        if (e.Key == Key.Tab && !string.IsNullOrEmpty(_currentSuggestion))
        {
            e.Handled = true;
            AcceptSuggestion();
        }
        // 处理Esc键清除建议
        else if (e.Key == Key.Escape && !string.IsNullOrEmpty(_currentSuggestion))
        {
            e.Handled = true;
            ClearSuggestion();
            UpdateStatus("就绪", Brushes.Green);
            Console.WriteLine("用户按下 ESC，清除建议");
        }
    }

    private void AcceptSuggestion()
    {
        if (!string.IsNullOrEmpty(_currentSuggestion))
        {
            var caretIndex = EditorBox.CaretIndex;
            var newText = EditorBox.Text.Insert(caretIndex, _currentSuggestion);
            EditorBox.Text = newText;

            // 确保光标可见并滚动到光标位置
            EditorBox.Focus();
            Dispatcher.BeginInvoke(new Action(() =>
            {
                EditorBox.CaretIndex = newText.Length; 
                EditorBox.ScrollToEnd();
                EditorBox.Focus();
            }), DispatcherPriority.Background);

            Console.WriteLine($"用户接受建议: \"{_currentSuggestion}\"");

            ClearSuggestion();
            UpdateStatus("建议已接受", Brushes.Green);

            // 1.5秒后恢复默认状态
            var timer = new Timer(1500);
            timer.Elapsed += (s, args) =>
            {
                Dispatcher.Invoke(() => UpdateStatus("就绪", Brushes.Green));
                timer.Stop();
            };
            timer.Start();
        }
    }

    // 同步滚动
    private void EditorScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        // 注意：由于两个文本框都在同一个Grid中且大小相同，所以它们自然会同步
        // 如果需要更精确的控制，可以在这里添加额外的同步逻辑
    }
}