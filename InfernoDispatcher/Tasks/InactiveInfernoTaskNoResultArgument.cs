namespace InfernoDispatcher.Tasks
{
    public class InactiveInfernoTaskNoResultArgument<TArgument> : InfernoTaskNoResultWithArgument<TArgument>, IInactiveInfernoTask
    {
        public InactiveInfernoTaskNoResultArgument(Action<TArgument> callback, params InfernoTask[] froms)
            : base(callback, froms)
        {

        }
    }
}