using System.Text.Encodings.Web;

namespace EMall.Common.EmailSender;

public static class ConfirmationEmailTemplate
{
    public static string Create(string confirmationUrl)
    {
        var safeConfirmationUrl = HtmlEncoder.Default.Encode(confirmationUrl);

        return $$"""
            <!doctype html>
            <html lang="bg">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <meta name="x-apple-disable-message-reformatting">
                <title>Потвърдете имейла си — TechMall</title>
            </head>
            <body style="margin:0;padding:0;background-color:#f1f5f5;font-family:Arial,Helvetica,sans-serif;color:#183238;">
                <div style="display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;">
                    Потвърдете имейла си, за да активирате своя профил в TechMall.
                </div>
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#f1f5f5;padding:32px 12px;">
                    <tr>
                        <td align="center">
                            <table role="presentation" width="600" cellpadding="0" cellspacing="0" border="0" style="width:100%;max-width:600px;background-color:#ffffff;border:1px solid #e0e8e9;border-radius:16px;overflow:hidden;">
                                <tr>
                                    <td style="padding:26px 32px;background-color:#0e3b43;">
                                        <table role="presentation" cellpadding="0" cellspacing="0" border="0">
                                            <tr>
                                                <td width="42" height="42" align="center" valign="middle" style="width:42px;height:42px;background-color:#f5b544;border-radius:11px;color:#0e3b43;font-size:22px;font-weight:800;">T</td>
                                                <td style="padding-left:12px;color:#ffffff;font-size:23px;font-weight:800;letter-spacing:-0.5px;">Tech<span style="color:#f5b544;">Mall</span></td>
                                            </tr>
                                        </table>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding:40px 36px 20px;">
                                        <p style="margin:0 0 12px;color:#17606c;font-size:12px;font-weight:700;letter-spacing:1.4px;text-transform:uppercase;">Добре дошли</p>
                                        <h1 style="margin:0;color:#183238;font-size:28px;line-height:1.25;font-weight:700;">Потвърдете имейла си</h1>
                                        <p style="margin:18px 0 0;color:#52676c;font-size:16px;line-height:1.65;">
                                            Благодарим ви, че създадохте профил в TechMall! Потвърдете имейл адреса си чрез бутона по-долу, за да активирате профила си и да започнете да пазарувате.
                                        </p>
                                    </td>
                                </tr>
                                <tr>
                                    <td align="center" style="padding:12px 36px 28px;">
                                        <a href="{{safeConfirmationUrl}}" style="display:inline-block;padding:15px 28px;background-color:#f5b544;border:1px solid #f5b544;border-radius:9px;color:#342600;font-size:16px;font-weight:700;line-height:1.2;text-decoration:none;">Потвърди имейла</a>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding:0 36px 32px;">
                                        <p style="margin:0;color:#667a7f;font-size:13px;line-height:1.6;">
                                            Ако бутонът не работи, копирайте този адрес и го отворете в браузъра си:
                                        </p>
                                        <p style="margin:9px 0 0;word-break:break-all;font-size:13px;line-height:1.6;">
                                            <a href="{{safeConfirmationUrl}}" style="color:#17606c;text-decoration:underline;">{{safeConfirmationUrl}}</a>
                                        </p>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding:20px 36px;background-color:#f7f9f9;border-top:1px solid #e7eded;">
                                        <p style="margin:0;color:#718287;font-size:12px;line-height:1.6;">
                                            Ако не сте създали профил в TechMall, можете спокойно да игнорирате този имейл.
                                        </p>
                                        <p style="margin:8px 0 0;color:#718287;font-size:12px;">С удоволствие, екипът на TechMall</p>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </body>
            </html>
            """;
    }
}
