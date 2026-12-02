namespace Erth.Domain.Common {
    /// <summary>성공 값이 없는 결과용 (void 대신).</summary>
    public readonly struct Unit {
        public static readonly Unit Value = default;
    }

    /// <summary>
    /// 예측 가능한 실패를 예외 대신 값으로 돌려준다 (개념편 6.3 Result 패턴).
    /// 호출자는 switch 패턴 매칭으로 성공/실패를 모두 처리한다.
    /// </summary>
    public abstract record Result<T, E> {
        private Result() {
        }

        public sealed record Success(T Data) : Result<T, E>;

        public sealed record Failure(E Error) : Result<T, E>;

        public static Result<T, E> Ok(T data) {
            return new Success(data);
        }

        public static Result<T, E> Fail(E error) {
            return new Failure(error);
        }

        public bool IsSuccess => this is Success;
    }
}
