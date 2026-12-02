using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework
{
	/// <summary>
	/// .net 비동기 Task 결과값을 캡슐화하는 클래스.
	/// 참고: https://alunablog.com/2018/02/04/csharp-tpl-socket-methods/
	/// </summary>
	public class Result
	{
		/// <summary></summary>
		protected Result(int errorCode, string errorDesc)
		{
			ErrorCode = errorCode;
			ErrorDesc = errorDesc;

		}

		/// <summary></summary>
		public bool Success { get { return ErrorCode == 0; } }

		/// <summary></summary>
		public string ErrorDesc { get; }

		/// <summary></summary>
		public int ErrorCode { get; }

		/// <summary></summary>
		public bool Failure => !Success;

		/// <summary></summary>
		public static Result Fail(string message)
		{
			return new Result(-1, message);
		}

		/// <summary></summary>
		public static Result Fail(int errorCode, string message)
		{
			return new Result(errorCode, message);
		}

		/// <summary></summary>
		public static Result<T> Fail<T>(int errorCode, string message)
		{
			return new Result<T>(default(T), errorCode, message);
		}

		/// <summary></summary>
		public static Result Ok()
		{
			return new Result(0, string.Empty);
		}

		/// <summary></summary>
		public static Result<T> Ok<T>(T value)
		{
			return new Result<T>(value, 0, string.Empty);
		}

		/// <summary></summary>
		public static Result Combine(params Result[] results)
		{
			foreach (Result result in results)
			{
				if (result.Failure)
				{
					return result;
				}
			}

			return Ok();
		}
	}

	/// <summary></summary>
	public class Result<T> : Result
	{
		/// <summary></summary>
		protected internal Result(T value, int errorCode, string errorDesc)
			: base(errorCode, errorDesc)
		{
			Value = value;
		}

		/// <summary></summary>
		public T Value { get; }
	}
}
