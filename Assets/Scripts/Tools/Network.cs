using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using InnerMediaPlayer.Logical;
using InnerMediaPlayer.Models;
using InnerMediaPlayer.Models.Signal;
using LitJson;
using UnityEngine;
using UnityEngine.Networking;
using Zenject;

#pragma warning disable IDE0051

namespace InnerMediaPlayer.Tools
{
    internal class Network : IInitializable, IDisposable
    {
        internal const string SearchUrl = "https://music.163.com/weapi/cloudsearch/get/web";
        internal const string SongUrl = "https://music.163.com/weapi/song/enhance/player/url/v1";
        internal const string LoginUrl = "https://music.163.com/weapi/login/qrcode/unikey";
        internal const string LyricUrl = "https://music.163.com/weapi/song/lyric";
        internal const string ArtistUrl = "https://music.163.com/artist";
        internal const string AlbumUrl = "https://music.163.com/album";
        internal const string QrCodeUrl = "https://music.163.com/weapi/login/qrcode/client/login";
        internal const string QrCodeGenerateUrl = "https://music.163.com/login";
        internal const string LoginRefreshUrl = "https://music.163.com/weapi/need/login/forplay";

        internal const string Params = "params";
        internal const string CsrfToken = "csrf_token";
        internal const string EncSeckey = "encSecKey";

        internal const string ArtistXPath = "//body/div/div/div/div/div/div/div/div/textarea";
        internal const string AlbumXPath = "//body/div/div/div/div/div/div/textarea";

        private readonly SongRequest _songRequest;
        private readonly Crypto _crypto;
        private readonly Cookies _cookies;
        private readonly Dictionary<string, string> _formFields;
        private readonly Dictionary<string, string> _urlRequestCookies;
        private readonly SignalBus _signalBus;

        internal Network(Crypto crypto, Cookies cookies, SignalBus signalBus)
        {
            _crypto = crypto;
            _cookies = cookies;
            _formFields = new Dictionary<string, string>(5) { { EncSeckey, _crypto._encSecKey } };
            _urlRequestCookies = new Dictionary<string, string>();
            _songRequest = new SongRequest();
            _signalBus = signalBus;
        }

        public void Initialize()
        {
            _urlRequestCookies.Add(QrCodeUrl, _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.RememberMe]);
            _urlRequestCookies.Add(LoginUrl, _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.RememberMe]);
            _urlRequestCookies.Add(QrCodeGenerateUrl, _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.RememberMe]);
            _signalBus.Subscribe<CookieSpreadSignal>(AfterSetCsrfCookie);
        }

        public void Dispose()
        {
            _signalBus.Unsubscribe<CookieSpreadSignal>(AfterSetCsrfCookie);
        }

        internal void ResetMusicU()
        {
            if (_urlRequestCookies.ContainsKey(LoginRefreshUrl))
                _urlRequestCookies[LoginRefreshUrl] = _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName,
                    Cookies.WmTidName, Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName,
                    Cookies.MusicU, Cookies.RememberMe];
            else
                _urlRequestCookies.Add(LoginRefreshUrl,
                    _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName,
                        Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.MusicU, Cookies.RememberMe]);
        }

        internal void ResetCsrfTokenAndMusicU()
        {
            if (!_urlRequestCookies.ContainsKey(LoginRefreshUrl))
            {
                _urlRequestCookies.Add(SearchUrl,
                    _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName,
                        Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName, Cookies.MusicU]);
                _urlRequestCookies.Add(SongUrl,
                    _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName,
                        Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName, Cookies.MusicU]);
                _urlRequestCookies.Add(LyricUrl,
                    _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName,
                        Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName, Cookies.MusicU]);
                _urlRequestCookies.Add(ArtistUrl,
                    _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName,
                        Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName, Cookies.MusicU]);
                _urlRequestCookies.Add(AlbumUrl,
                    _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName,
                        Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName, Cookies.MusicU]);
                _urlRequestCookies.Add(LoginRefreshUrl,
                    _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName, Cookies.SnakerIdName,
                        Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.MusicU, Cookies.RememberMe]);
            }
            else
            {
                _urlRequestCookies[SearchUrl] = _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName,
                    Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName,
                    Cookies.MusicU];
                _urlRequestCookies[SongUrl] = _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName,
                    Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName,
                    Cookies.MusicU];
                _urlRequestCookies[LyricUrl] = _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName,
                    Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName,
                    Cookies.MusicU];
                _urlRequestCookies[ArtistUrl] = _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName,
                    Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName,
                    Cookies.MusicU];
                _urlRequestCookies[AlbumUrl] = _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName, Cookies.WmTidName,
                    Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName, Cookies.CsrfTokenName,
                    Cookies.MusicU];
                _urlRequestCookies[LoginRefreshUrl] = _cookies[Cookies.NmTidName, Cookies.GdxidpyhxdEName,
                    Cookies.WmTidName, Cookies.SnakerIdName, Cookies.JsessionIdWyyyName, Cookies.SDeviceIdName,
                    Cookies.MusicU, Cookies.RememberMe];
            }
        }

        private void AfterSetCsrfCookie(CookieSpreadSignal signal)
        {
            _songRequest.csrf_token = signal.CsrfToken;
        }

        internal async Task<(string json, Dictionary<string, string> headers)> PostWithHeadersAsync(string url, string json)
        {
            string param = _crypto.Encrypt(json);
            WWWForm form = new WWWForm();
            form.AddField("params", param);
            form.AddField("encSecKey", _crypto._encSecKey);
            using UnityWebRequest webRequest = UnityWebRequest.Post(url, form);
            SetRequestHeaders(webRequest, url);
            await webRequest.SendWebRequest();
            if (webRequest.result != UnityWebRequest.Result.Success)
                throw new UnityException(webRequest.error);
            return (webRequest.downloadHandler.text, webRequest.GetResponseHeaders());
        }

        /// <summary>
        /// 返回数据及标头响应数据，一般需要的是Set-Cookie字段
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="url"></param>
        /// <param name="object"></param>
        /// <returns></returns>
        internal async Task<(string json, Dictionary<string, string> headers)> PostWithHeadersAsync<T>(string url, T @object)
            where T : class
        {
            string param = _crypto.Encrypt(@object);
            WWWForm form = new WWWForm();
            form.AddField("params", param);
            form.AddField("encSecKey", _crypto._encSecKey);
            using UnityWebRequest webRequest = UnityWebRequest.Post(url, form);
            SetRequestHeaders(webRequest, url);
            await webRequest.SendWebRequest();
            if (webRequest.result != UnityWebRequest.Result.Success)
                throw new UnityException(webRequest.error);
            return (webRequest.downloadHandler.text, webRequest.GetResponseHeaders());
        }

        internal async Task<string> PostAsync(string url, string json, bool needCsrfToken = false)
        {
            string param = _crypto.Encrypt(json);
            if (_formFields.ContainsKey(Params))
                _formFields.Remove(Params);
            _formFields.Add(Params, param);
            switch (needCsrfToken)
            {
                case true when !_formFields.ContainsKey(CsrfToken):
                    Cookies.Cookie cookie = _cookies.GetCsrfToken();
                    _formFields.Add(CsrfToken, cookie.value);
                    break;
                case false when _formFields.ContainsKey(CsrfToken):
                    _formFields.Remove(CsrfToken);
                    break;
            }

            using UnityWebRequest webRequest = UnityWebRequest.Post(url, _formFields);
            SetRequestHeaders(webRequest, url);
            await webRequest.SendWebRequest();
            if (webRequest.result != UnityWebRequest.Result.Success)
                throw new UnityException(webRequest.error);

            return Encoding.UTF8.GetString(webRequest.downloadHandler.data);
        }

        internal async Task<string> PostAsync<T>(string url, T @object, bool needCsrfToken = false)
            where T : class
        {
            string param = _crypto.Encrypt(@object);
            if (_formFields.ContainsKey(Params))
                _formFields.Remove(Params);
            _formFields.Add(Params, param);
            switch (needCsrfToken)
            {
                case true when !_formFields.ContainsKey(CsrfToken):
                    Cookies.Cookie cookie = _cookies.GetCsrfToken();
                    _formFields.Add(CsrfToken, cookie.value);
                    break;
                case false when _formFields.ContainsKey(CsrfToken):
                    _formFields.Remove(CsrfToken);
                    break;
            }

            using UnityWebRequest webRequest = UnityWebRequest.Post(url, _formFields);
            SetRequestHeaders(webRequest, url);
            await webRequest.SendWebRequest();
            if (webRequest.result == UnityWebRequest.Result.Success)
                return Encoding.UTF8.GetString(webRequest.downloadHandler.data);
            //快速点击两次会出现Unity65错误，当前最佳解决方法为再post一遍
            using UnityWebRequest request = UnityWebRequest.Post(url, _formFields);
            SetRequestHeaders(request, url);
            await request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
                throw new HttpRequestException(request.error);
            return Encoding.UTF8.GetString(webRequest.downloadHandler.data);
        }

        internal async Task<string> PostAsync(string url)
        {
            using UnityWebRequest unityWebRequest = UnityWebRequest.Post(url, _formFields);
            SetRequestHeaders(unityWebRequest, url);
            await unityWebRequest.SendWebRequest();
            if (unityWebRequest.result == UnityWebRequest.Result.Success)
                return Encoding.UTF8.GetString(unityWebRequest.downloadHandler.data);
            using UnityWebRequest webRequest = UnityWebRequest.Post(url, _formFields);
            SetRequestHeaders(webRequest, url);
            await webRequest.SendWebRequest();
            if (webRequest.result != UnityWebRequest.Result.Success)
                throw new UnityException(webRequest.error);
            return Encoding.UTF8.GetString(webRequest.downloadHandler.data);
        }

        internal async Task<string> PostAsync(string url, WWWForm wwwForm)
        {
            using UnityWebRequest unityWebRequest = UnityWebRequest.Post(url, wwwForm);
            SetRequestHeaders(unityWebRequest, url);
            await unityWebRequest.SendWebRequest();
            if (unityWebRequest.result != UnityWebRequest.Result.Success)
                throw new UnityException(unityWebRequest.error);
            return Encoding.UTF8.GetString(unityWebRequest.downloadHandler.data);
        }

        internal async Task<string> GetAsync(string url, params string[] keyValue)
        {
            Uri uri = CombineUri(url, keyValue);
            using UnityWebRequest unityWebRequest = UnityWebRequest.Get(uri);
            SetRequestHeaders(unityWebRequest, url);
            await unityWebRequest.SendWebRequest();
            if (unityWebRequest.result != UnityWebRequest.Result.Success)
                throw new UnityException(unityWebRequest.error);
            return Encoding.UTF8.GetString(unityWebRequest.downloadHandler.data);
        }

        internal async Task<AudioClip> GetAudioClipAsync(string url, string md5, AudioType audioType, string songType = "")
        {
            //接口返回的部分歌曲地址仍为 http，而 Unity 6 默认不允许不安全的连接，统一升级为 https
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url.Substring("http://".Length);
            using UnityWebRequest unityWebRequest = UnityWebRequestMultimedia.GetAudioClip(url, audioType);
            SetRequestHeaders(unityWebRequest, string.Empty);
            await unityWebRequest.SendWebRequest();
            if (unityWebRequest.result != UnityWebRequest.Result.Success)
                throw new UnityException(unityWebRequest.error);
            if (!_crypto.Md5Verify(md5, unityWebRequest.downloadHandler.data))
                Debug.LogError($"md5校验未通过。\nRequest:{md5}");
            if (!(unityWebRequest.downloadHandler is DownloadHandlerAudioClip downloadHandlerAudioClip)) 
                return null;
            downloadHandlerAudioClip.streamAudio = true;

            #region Test

            //DownloadToDesktop(downloadHandlerAudioClip, md5, songType);

            #endregion

            return downloadHandlerAudioClip.audioClip;
        }

        internal async Task<AudioClip> GetAudioClipAsync(SongResult songResult)
        {
            DataItem item = songResult.data[0];
            AudioClip clip = await GetAudioClipAsync(item.url, item.md5, item.ConvertType(), item.type);
            return clip;
        }

        internal async Task<SongResult> GetSongResultDetailAsync(long id)
        {
            _songRequest.ids = id.ToString();
            //由歌曲获取到歌曲详情，包括播放的url
            string json = await PostAsync(SongUrl, _songRequest, true);
#if UNITY_EDITOR && UNITY_DEBUG
            Debug.Log(json);
#endif
            SongResult songResult = JsonMapper.ToObject<SongResult>(json);
            return songResult;
        }

        internal async Task<Texture2D> GetTextureAsync(string url, params string[] keyValue)
        {
            //部分搜索结果（如未上传头像的歌手）的图片地址为空，此时不发起请求直接返回空
            if (string.IsNullOrWhiteSpace(url))
                return null;
            Uri uri;
            try
            {
                uri = CombineUri(url, keyValue);
            }
            catch (Exception e)
            {
                //图片地址格式错误时转换为统一的请求异常，便于调用方提示错误信息
                throw new HttpRequestException(e.Message);
            }
            using UnityWebRequest unityWebRequest = UnityWebRequestTexture.GetTexture(uri);
            SetRequestHeaders(unityWebRequest, string.Empty);
            try
            {
                await unityWebRequest.SendWebRequest();
            }
            catch (InvalidOperationException e)
            {
                throw new HttpRequestException(e.Message);
            }
            if (unityWebRequest.result == UnityWebRequest.Result.Success)
                return DownloadHandlerTexture.GetContent(unityWebRequest);
            if (unityWebRequest.error.Contains("404"))
                return null;
            throw new HttpRequestException(unityWebRequest.error);
        }

        internal async Task<Sprite> GetPictureAsync(string picUrl)
        {
            Texture2D texture = await GetTextureAsync(picUrl, "param", "200y200");
            if (texture == null)
                return null;
            Rect rect = new Rect(0, 0, texture.width, texture.height);
            Sprite sprite = Sprite.Create(texture, rect, Vector2.one * 0.5f, 100);
            return sprite;
        }

        internal void UpdateFormData(string key, string newValue)
        {
            if (_formFields.ContainsKey(key))
            {
                _formFields[key] = newValue;
                return;
            }

            _formFields.Add(key, newValue);
        }

        internal Uri CombineUri(string url, params string[] keyValue)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentException($"需要组合的地址为空。Url:\"{url}\"");
            if (keyValue.Length % 2 != 0)
                throw new ArgumentException($"需要的键值对的长度不正确。Length:{keyValue.Length}");
            //接口返回的部分图片地址仍为 http，而 Unity 6 默认不允许不安全的连接，统一升级为 https
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url.Substring("http://".Length);
            UriBuilder uriBuilder = new UriBuilder(url);
            StringBuilder stringBuilder = new StringBuilder();

            for (int i = 0; i < keyValue.Length; i++)
            {
                stringBuilder.Append(Regex.Unescape(keyValue[i]));
                stringBuilder.Append('=');
                i++;
                stringBuilder.Append(Regex.Unescape(keyValue[i]));
                stringBuilder.Append('&');
            }

            stringBuilder.Length--;
            uriBuilder.Query = stringBuilder.ToString();

            return uriBuilder.Uri;
        }

        private async void DownloadToDesktop(DownloadHandlerAudioClip downloadHandler, string fileName, string audioType)
        {
            string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string filePath = Path.Combine(folderPath, $"{fileName}.{audioType}");
            if(File.Exists(filePath))
                return;
            using FileStream fileStream = File.Create(filePath, downloadHandler.data.Length);
            await fileStream.WriteAsync(downloadHandler.data, 0, downloadHandler.data.Length);
        }

        private void SetRequestHeaders(UnityWebRequest unityWebRequest, string requestedUrl)
        {
            unityWebRequest.SetRequestHeader("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/115.0.0.0 Safari/537.36");
            unityWebRequest.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
            unityWebRequest.SetRequestHeader("Accept", "*/*");
            unityWebRequest.SetRequestHeader("Accept-Language",
                "zh-CN,zh;q=0.9,en-US;q=0.8,en;q=0.7,zh-TW;q=0.6,or;q=0.5");
            unityWebRequest.SetRequestHeader("Dnt", "1");
            if (_urlRequestCookies.TryGetValue(requestedUrl, out string cookie))
                unityWebRequest.SetRequestHeader("Cookie", cookie);
        }
    }
}