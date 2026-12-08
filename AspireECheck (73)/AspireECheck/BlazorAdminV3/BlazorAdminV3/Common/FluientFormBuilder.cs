namespace BlazorAdminV3.Common
{
    public abstract class FormField
    {
        public string Name { get; }
        public string Type { get; }

        protected FormField(string name, string type)
        {
            Name = name;
            Type = type;
        }
    }

    public class TextField : FormField
    {
        public bool Required { get; }

        public TextField(string name, bool required)
            : base(name, "text")
        {
            Required = required;
        }
    }

    public class NumberField : FormField
    {
        public NumberField(string name) : base(name, "number") { }
    }

    public class SelectField : FormField
    {
        public string[] Options { get; }

        public SelectField(string name, string[] options)
            : base(name, "select")
        {
            Options = options;
        }
    }

    public class FormBuilder
    {
        private readonly List<FormField> _fields = new();

        public FormBuilder AddTextField(string name, bool required = false)
        {
            _fields.Add(new TextField(name, required));
            return this;
        }

        public FormBuilder AddNumberField(string name)
        {
            _fields.Add(new NumberField(name));
            return this;
        }

        public FormBuilder AddSelectField(string name, IEnumerable<string> options)
        {
            _fields.Add(new SelectField(name, options.ToArray()));
            return this;
        }

        public List<FormField> Build() => _fields;
    }
    /*
     var form = new FormBuilder()
    .AddTextField("Name", required: true)
    .AddNumberField("Age")
    .AddSelectField("Country", new[] { "Taiwan", "USA", "Japan" })
    .Build();
     */

    /*
     @foreach (var field in form)
{
    if (field is TextField text)
    {
        <InputText Placeholder="@text.Name" class="form-control" />
    }
    else if (field is NumberField number)
    {
        <InputNumber<int> Placeholder="@number.Name" class="form-control" />
    }
    else if (field is SelectField select)
    {
        <select class="form-control">
            @foreach (var opt in select.Options)
            {
                <option>@opt</option>
            }
        </select>
    }
}

     */




    // A minimal Fluent Workflow Builder in C#

    public abstract class WorkflowStep
    {
        public string Name { get; set; }
        public abstract Task ExecuteAsync();
    }

    public class LogStep : WorkflowStep
    {
        private readonly string _message;

        public LogStep(string name, string message)
        {
            Name = name;
            _message = message;
        }

        public override Task ExecuteAsync()
        {
            Console.WriteLine($"[Log:{Name}] {_message}");
            return Task.CompletedTask;
        }
    }

    public class DelayStep : WorkflowStep
    {
        private readonly int _milliseconds;

        public DelayStep(string name, int milliseconds)
        {
            Name = name;
            _milliseconds = milliseconds;
        }

        public override async Task ExecuteAsync()
        {
            Console.WriteLine($"[Delay:{Name}] Waiting {_milliseconds}ms...");
            await Task.Delay(_milliseconds);
        }
    }

    public class WorkflowBuilder
    {
        private readonly List<WorkflowStep> _steps = new();

        public WorkflowBuilder Log(string name, string message)
        {
            _steps.Add(new LogStep(name, message));
            return this;
        }

        public WorkflowBuilder Delay(string name, int milliseconds)
        {
            _steps.Add(new DelayStep(name, milliseconds));
            return this;
        }

        public Workflow Build() => new Workflow(_steps);
    }

    public class Workflow
    {
        private readonly IEnumerable<WorkflowStep> _steps;

        public Workflow(IEnumerable<WorkflowStep> steps)
        {
            _steps = steps;
        }

        public async Task RunAsync()
        {
            foreach (var step in _steps)
            {
                await step.ExecuteAsync();
            }
        }
    }

    // Example usage:
    // var workflow = new WorkflowBuilder()
    //     .Log("Start", "Workflow begins")
    //     .Delay("Wait", 1000)
    //     .Log("End", "Workflow complete")
    //     .Build();
    // await workflow.RunAsync();

}
