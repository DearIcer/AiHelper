# AiHelper

WPF实现文本框AI补全功能，使用DeepSeek API提供智能补全建议。

## 使用方法

1. 获取DeepSeek API Key
2. 在应用启动后，在API Key输入框中输入您的API Key并点击“保存API Key”
3. 在文本编辑区域开始输入内容
4. 程序会在您暂停输入1秒后自动请求AI补全建议
5. 如有补全建议显示在灰色文本中，可按Tab键接受或按Esc键取消

## 配置说明

- API Key通过界面保存在应用设置中
- 请求防抖时间为1秒
- 最大返回token数为30
- Temperature设置为0.3以获得相对稳定的输出

## 依赖项

- Newtonsoft.Json
- System.Net.Http
- WPF相关库

## 许可证

本项目基于MIT许可证开源，请参阅[LICENSE](LICENSE)文件了解详细信息。
