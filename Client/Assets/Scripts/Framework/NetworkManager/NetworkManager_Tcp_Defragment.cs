using UnityEngine;
using System.IO;
using System.Net.Sockets;
using System.Net;
using System;

using System.Collections.Generic;
using System.Security.Cryptography;
using GameLogicInternal;
#if MONO_BACKEND
using Unity.IO.Compression;
#else
using System.IO.Compression;
#endif
using Engine.Framework;
using System.Reflection;

public partial class NetworkManager {

	public partial class Tcp
	{
		internal static Queue<Callback> _recvMessages = new Queue<Callback>();

		public static void ClearRecvMsgQueue()
		{
			lock (_recvMessages)
			{
				_recvMessages.Clear();
			}
		}
		//public struct TcpRecvData
		//{
		//	public MemoryStream rawData;
		//	public int reqNo;
		//}

		//static List<TcpRecvData> _recvQueue = new List<TcpRecvData>();

		private void Defragment(MemoryStream transferred)
        {
			if (DontSendRecvForTest)
				return;

			var buffer = transferred.GetBuffer();

            int blockSize = 0;
            int readBytes = 0;

            while (transferred.Length - readBytes > sizeof(int))
            {
                blockSize = BitConverter.ToInt32(buffer, readBytes);
                if (blockSize < 1 || blockSize > 65535)
                {
                    transferred.Seek(transferred.Length, SeekOrigin.Begin);
                    Disconnect();
					return;
                }

                if (blockSize + readBytes > transferred.Length) { break; }
				
                Stream stream = new MemoryStream(buffer, readBytes + 4, blockSize - 4);

                CryptoStream csEncrypt = null;
                if (aesAlg != null)
                {
                    ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);
                    csEncrypt = new CryptoStream(stream, decryptor, CryptoStreamMode.Read);
                    stream = csEncrypt;
                }

				MemoryStream result = new MemoryStream();
				GZipStream compressionStream = null;
				if (UseCompression)
				{
					compressionStream = new GZipStream(stream, CompressionMode.Decompress, true);
					//ICSharpCode.SharpZipLib.GZip.GZipInputStream compressionStream = new ICSharpCode.SharpZipLib.GZip.GZipInputStream(stream);

					stream = compressionStream;
				}
				stream.CopyTo(result);

				//byte[] buf = new byte[2048];
				//int amt = -1;
				//while (true)
				//{
				//	amt = compressionStream.Read(buf, 0, buf.Length);
				//	if (amt == 0)
				//	{
				//		break;
				//	}
				//	result.Write(buf, 0, amt);
				//}

				if (UseCompression)
				{
					compressionStream.Dispose();
				}
				result.Seek(0, SeekOrigin.Begin);
                readBytes += blockSize;

				// 수신 스레드에서 패킷마다 호출되므로 라이브 빌드에서는 끈다.
				if (!FrApplication.IsLiveMode)
					Debug.Log("[Recv Packet Size] Raw:" + I18N.Number(blockSize) + " Decompresssed:" + I18N.Number(result.Length));

				OnRead(result);
            }
			
			transferred.Seek(readBytes, SeekOrigin.Begin);
        }

		private void OnRead(MemoryStream transferred)
        {
            int offset = 0;
            byte[] buffer = transferred.GetBuffer();

			while ((transferred.Length - offset) > sizeof(ushort))
            {

                int size = BitConverter.ToInt32(buffer, offset);

                if (size > transferred.Length - offset)
                {
                    break;
                }

                int pid = BitConverter.ToInt32(buffer, offset + 4);
                int seq = BitConverter.ToInt32(buffer, offset + 8);
				if (!FrApplication.IsLiveMode)
					Debug.Log("tcp pid:" + pid);
				MemoryStream msg = new MemoryStream(buffer, offset + headerSize, size - headerSize, true, true);
                offset += size;

				//if (seq != 0)
				//{
				//	lock (_recvQueue)
				//	{
				//		_recvQueue.Add(new TcpRecvData() { reqNo = seq, rawData = msg });
				//	}
				//}
				//else
				//{
				//}

				if (seq != 0)
                {
                    lock (_recvMessages)
                    {
						_recvMessages.Enqueue(() =>
						{
							var cis = new Google.Protobuf.CodedInputStream(msg);

							SendData sendData = null;
							lock (NetworkManager.Instance._sendQueue)
							{
								sendData = NetworkManager.Instance._sendQueue.Find(sd => sd.SeqNo == seq);
							}

							if (sendData == null)
								return;

//#if UNITY_EDITOR || MONO_BACKEND
							if (sendData.SentCnt==1 && DeveloperConfig.Instance.network.ignoreFirstResp) // 재시도 메커니즘 테스트용. 응답을 무시한다.
							{
								if (FrontInfo.loggingAllowed)
									NetworkManager._RecvLog(sendData.protoMsg, seq, true);
								
								sendData.SentTime = new DateTime(0); // 바로 Timeout발생 유도.
								return;
							}
//#endif

							sendData.protoMsg.MergeFrom(cis);

							if (FrontInfo.loggingAllowed)
								NetworkManager._RecvLog(sendData.protoMsg, seq, false);

							sendData.State = SendData.States.Acked;

							NetUtil.ShowWaitingUI(false);

							NetUtil.ResetAutoRetryCnts();

							try
							{
								sendData.Callback();
							}
							catch (Exception e)
							{
								Debug.Log("OnRead Exception: " + e.Message);
								throw;
							}
							finally
							{
								//--string typeName = NetUtil.GetProtobufMsgTypeName(sendData.protoMsg);
								//--HomeEventBroker.Instance.OnAfterNetResponse(typeName);
								//--TutorialManager.Instance.OnAfterNetResponse(seq, typeName);

								// 응답처리까지 모드 끝났으니 SendData를 제거
								lock (NetworkManager.Instance._sendQueue)
								{
									NetworkManager.Instance._sendQueue.Remove(sendData);
								}

								//--if (PlayerManager.Instance != null)
								//--PlayerManager.Instance.TrySendILoveGamePlayerInfo();
							}
						});
                    }
                }
                else
                {
					var callback = Protocol.Api.Bind(NetworkManager.Instance._handler, this, pid, msg);
					//var callback = Handler.Bind(this, pid, msg);

					lock (_recvMessages)
                    {
                        _recvMessages.Enqueue(callback);
					}
                }
            }

            transferred.Seek(offset, SeekOrigin.Begin);
        }

		Callback test(object handler, INotifier notifier, MemoryStream stream)
		{
			var msg = Protocol.Actions.Encript.Parser.ParseFrom(stream);
			return () =>
			{

				Type type = handler.GetType();
				MethodInfo method = type.GetMethod("OnMessage", BindingFlags.Instance | BindingFlags.Public, null, new Type[] { notifier.GetType(), msg.GetType() }, null);
				method.Invoke(handler, new object[] { notifier, msg });

			};
		}
	}
	
}
