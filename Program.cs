using System;
using System.Collections.Generic;
using System.Linq;

namespace CpuSchedulingSimulator
{    
     public class Process
    {
        public int PID { get; set; }
        public int ArrivalTime { get; set; }
        public int BurstTime { get; set; }
        public int Priority { get; set; }         
        public int RemainingTime { get; set; }     
        public int CompletionTime { get; set; }
        public int TurnaroundTime { get; set; }
        public int WaitingTime { get; set; }
    }

    public class GanttBlock
    {
        public string Label { get; set; } = string.Empty;
        public int StartTime { get; set; }
        public int EndTime { get; set; }
        public bool IsIdle { get; set; }
    }

    public class ScheduleResult
    {
        public string AlgorithmName { get; set; } = string.Empty;
        public List<Process> Processes { get; set; } = new();
        public List<GanttBlock> GanttChart { get; set; } = new();
        public double AverageTurnaroundTime { get; set; }
        public double AverageWaitingTime { get; set; }
        public double CpuUtilization { get; set; }
    }
    public static class CpuScheduler
    {
        private static List<Process> CloneProcesses(List<Process> input)
        {
            return input.Select(p => new Process
            {
                PID = p.PID,
                ArrivalTime = p.ArrivalTime,
                BurstTime = p.BurstTime,
                Priority = p.Priority,
                RemainingTime = p.BurstTime
            }).ToList();
        }

        private static ScheduleResult BuildResult(string algoName, List<Process> completed, List<GanttBlock> gantt, int totalBusyTime)
        {
            int n = completed.Count;
            int totalTime = gantt.Count > 0 ? gantt[^1].EndTime : 0;

            return new ScheduleResult
            {
                AlgorithmName = algoName,
                Processes = completed.OrderBy(p => p.PID).ToList(),
                GanttChart = gantt,
                AverageTurnaroundTime = n > 0 ? completed.Average(p => p.TurnaroundTime) : 0,
                AverageWaitingTime = n > 0 ? completed.Average(p => p.WaitingTime) : 0,
                CpuUtilization = totalTime > 0 ? ((double)totalBusyTime / totalTime) * 100.0 : 0
            };
        }

        
        // FCFS 
     
        public static ScheduleResult RunFCFS(List<Process> inputProcesses)
        {
            var sortedInput = CloneProcesses(inputProcesses)
                .OrderBy(p => p.ArrivalTime)
                .ThenBy(p => p.PID)
                .ToList();

            var gantt = new List<GanttBlock>();
            var completed = new List<Process>();
            var readyQueue = new Queue<Process>();

            int currentTime = 0;
            int index = 0;
            int n = sortedInput.Count;
            int totalBusyTime = 0;

            while (completed.Count < n)
            {
                while (index < n && sortedInput[index].ArrivalTime <= currentTime)
                {
                    readyQueue.Enqueue(sortedInput[index]);
                    index++;
                }

                if (readyQueue.Count == 0)
                {
                    int nextArrival = sortedInput[index].ArrivalTime;
                    gantt.Add(new GanttBlock
                    {
                        Label = "IDLE",
                        StartTime = currentTime,
                        EndTime = nextArrival,
                        IsIdle = true
                    });
                    currentTime = nextArrival;
                    continue;
                }

                Process current = readyQueue.Dequeue();
                int start = currentTime;
                currentTime += current.BurstTime;
                totalBusyTime += current.BurstTime;

                current.CompletionTime = currentTime;
                current.TurnaroundTime = current.CompletionTime - current.ArrivalTime;
                current.WaitingTime = current.TurnaroundTime - current.BurstTime;

                completed.Add(current);
                gantt.Add(new GanttBlock
                {
                    Label = $"P{current.PID}",
                    StartTime = start,
                    EndTime = currentTime,
                    IsIdle = false
                });
            }

            return BuildResult("First Come First Served (FCFS)", completed, gantt, totalBusyTime);
        }

        // SJF (Non-Preemptive)
       
        public static ScheduleResult RunSJF(List<Process> inputProcesses)
        {
            var processes = CloneProcesses(inputProcesses);
            var gantt = new List<GanttBlock>();
            var completed = new List<Process>();

            int currentTime = 0;
            int n = processes.Count;
            int totalBusyTime = 0;

            while (completed.Count < n)
            {
                var available = processes
                    .Where(p => !completed.Contains(p) && p.ArrivalTime <= currentTime)
                    .OrderBy(p => p.BurstTime)
                    .ThenBy(p => p.ArrivalTime)
                    .ThenBy(p => p.PID)
                    .ToList();

                if (available.Count == 0)
                {
                    int nextArrival = processes
                        .Where(p => !completed.Contains(p))
                        .Min(p => p.ArrivalTime);

                    gantt.Add(new GanttBlock
                    {
                        Label = "IDLE",
                        StartTime = currentTime,
                        EndTime = nextArrival,
                        IsIdle = true
                    });
                    currentTime = nextArrival;
                    continue;
                }

                Process current = available.First();
                int start = currentTime;
                currentTime += current.BurstTime;
                totalBusyTime += current.BurstTime;

                current.CompletionTime = currentTime;
                current.TurnaroundTime = current.CompletionTime - current.ArrivalTime;
                current.WaitingTime = current.TurnaroundTime - current.BurstTime;

                completed.Add(current);
                gantt.Add(new GanttBlock
                {
                    Label = $"P{current.PID}",
                    StartTime = start,
                    EndTime = currentTime,
                    IsIdle = false
                });
            }

            return BuildResult("Shortest Job First (SJF - Non-Preemptive)", completed, gantt, totalBusyTime);
        }

          // SRTF (Preemptive SJF)
        public static ScheduleResult RunSRTF(List<Process> inputProcesses)
        {
            var processes = CloneProcesses(inputProcesses);
            var gantt = new List<GanttBlock>();
            var completed = new List<Process>();

            int currentTime = 0;
            int n = processes.Count;
            int totalBusyTime = 0;

            while (completed.Count < n)
            {
                var available = processes
                    .Where(p => p.RemainingTime > 0 && p.ArrivalTime <= currentTime)
                    .OrderBy(p => p.RemainingTime)
                    .ThenBy(p => p.ArrivalTime)
                    .ThenBy(p => p.PID)
                    .ToList();

                if (available.Count == 0)
                {
                    int nextArrival = processes
                        .Where(p => p.RemainingTime > 0)
                        .Min(p => p.ArrivalTime);

                    gantt.Add(new GanttBlock
                    {
                        Label = "IDLE",
                        StartTime = currentTime,
                        EndTime = nextArrival,
                        IsIdle = true
                    });
                    currentTime = nextArrival;
                    continue;
                }

                Process current = available.First();
                string label = $"P{current.PID}";

                
                if (gantt.Count > 0 && gantt[^1].Label == label && !gantt[^1].IsIdle)
                {
                    gantt[^1].EndTime++;
                }
                else
                {
                    gantt.Add(new GanttBlock
                    {
                        Label = label,
                        StartTime = currentTime,
                        EndTime = currentTime + 1,
                        IsIdle = false
                    });
                }

                current.RemainingTime--;
                currentTime++;
                totalBusyTime++;

                if (current.RemainingTime == 0)
                {
                    current.CompletionTime = currentTime;
                    current.TurnaroundTime = current.CompletionTime - current.ArrivalTime;
                    current.WaitingTime = current.TurnaroundTime - current.BurstTime;
                    completed.Add(current);
                }
            }

            return BuildResult("Shortest Remaining Time First (SRTF - Preemptive)", completed, gantt, totalBusyTime);
        }

        // Priority (Non-Preemptive)
       
        public static ScheduleResult RunPriorityNonPreemptive(List<Process> inputProcesses)
        {
            var processes = CloneProcesses(inputProcesses);
            var gantt = new List<GanttBlock>();
            var completed = new List<Process>();

            int currentTime = 0;
            int n = processes.Count;
            int totalBusyTime = 0;

            while (completed.Count < n)
            {
                var available = processes
                    .Where(p => !completed.Contains(p) && p.ArrivalTime <= currentTime)
                    .OrderBy(p => p.Priority)      
                    .ThenBy(p => p.ArrivalTime)
                    .ThenBy(p => p.PID)
                    .ToList();

                if (available.Count == 0)
                {
                    int nextArrival = processes
                        .Where(p => !completed.Contains(p))
                        .Min(p => p.ArrivalTime);

                    gantt.Add(new GanttBlock
                    {
                        Label = "IDLE",
                        StartTime = currentTime,
                        EndTime = nextArrival,
                        IsIdle = true
                    });
                    currentTime = nextArrival;
                    continue;
                }

                Process current = available.First();
                int start = currentTime;
                currentTime += current.BurstTime;
                totalBusyTime += current.BurstTime;

                current.CompletionTime = currentTime;
                current.TurnaroundTime = current.CompletionTime - current.ArrivalTime;
                current.WaitingTime = current.TurnaroundTime - current.BurstTime;

                completed.Add(current);
                gantt.Add(new GanttBlock
                {
                    Label = $"P{current.PID}",
                    StartTime = start,
                    EndTime = currentTime,
                    IsIdle = false
                });
            }

            return BuildResult("Priority Scheduling (Non-Preemptive)", completed, gantt, totalBusyTime);
        }
    }

     class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "CPU Scheduling Algorithms Simulator";

            while (true)
            {
                Console.Clear();
                Console.WriteLine("======================================================");
                Console.WriteLine("       CPU SCHEDULING ALGORITHMS SIMULATOR (C#)       ");
                Console.WriteLine("======================================================");
                Console.WriteLine("Select a Scheduling Algorithm:");
                Console.WriteLine("  1. First Come First Served (FCFS)");
                Console.WriteLine("  2. Shortest Job First (SJF - Non-Preemptive)");
                Console.WriteLine("  3. Shortest Remaining Time First (SRTF - Preemptive)");
                Console.WriteLine("  4. Priority Scheduling (Non-Preemptive)");
                Console.WriteLine("  0. Exit");
                Console.WriteLine("------------------------------------------------------");

                int choice = ReadInt("Enter your choice (0-4): ", 0, 4);
                if (choice == 0) break;

                bool isPriority = (choice == 4);
                int count = ReadInt("\nEnter number of processes: ", 1, 50);

                var processes = ReadProcesses(count, isPriority);

                ScheduleResult result = choice switch
                {
                    1 => CpuScheduler.RunFCFS(processes),
                    2 => CpuScheduler.RunSJF(processes),
                    3 => CpuScheduler.RunSRTF(processes),
                    4 => CpuScheduler.RunPriorityNonPreemptive(processes),
                    _ => throw new InvalidOperationException()
                };

                DisplayResults(result, isPriority);

                Console.WriteLine("\nPress any key to run another simulation...");
                Console.ReadKey();
            }
        }

        static List<Process> ReadProcesses(int count, bool includePriority)
        {
            var list = new List<Process>();
            Console.WriteLine("\n--- Enter Process Details ---");

            for (int i = 0; i < count; i++)
            {
                int pid = i + 1; 
                Console.WriteLine($"\nProcess P{pid}:");
                int at = ReadInt("  Arrival Time (AT)  : ", 0, 10000);
                int bt = ReadInt("  Burst Time (BT)    : ", 1, 10000);
                int priority = 0;

                if (includePriority)
                {
                    priority = ReadInt("  Priority: ", 1, 1000);
                }

                list.Add(new Process
                {
                    PID = pid,
                    ArrivalTime = at,
                    BurstTime = bt,
                    Priority = priority
                });
            }

            return list;
        }

        static void DisplayResults(ScheduleResult result, bool showPriority)
        {
            Console.WriteLine("\n======================================================");
            Console.WriteLine($"RESULTS: {result.AlgorithmName}");
            Console.WriteLine("======================================================");

            // 1. Gantt Chart
            Console.WriteLine("\n[Gantt Chart]");
            Console.Write("|");
            foreach (var block in result.GanttChart)
            {
                Console.Write($"  {block.Label,-4} |");
            }
            Console.WriteLine();

            if (result.GanttChart.Count > 0)
            {
                Console.Write($"{result.GanttChart[0].StartTime,-8}");
                foreach (var block in result.GanttChart)
                {
                    Console.Write($"{block.EndTime,-8}");
                }
                Console.WriteLine();
            }

            // 2. Metrics Table
            Console.WriteLine("\n[Process Scheduling Table]");
            if (showPriority)
            {
                Console.WriteLine("-----------------------------------------------------------------------");
                Console.WriteLine("| PID  | AT   | BT   | Priority | CT   | TAT (CT-AT) | WT (TAT-BT)    |");
                Console.WriteLine("-----------------------------------------------------------------------");
                foreach (var p in result.Processes)
                {
                    Console.WriteLine($"| P{p.PID,-3} | {p.ArrivalTime,-4} | {p.BurstTime,-4} | {p.Priority,-8} | {p.CompletionTime,-4} | {p.TurnaroundTime,-11} | {p.WaitingTime,-14} |");
                }
                Console.WriteLine("-----------------------------------------------------------------------");
            }
            else
            {
                Console.WriteLine("------------------------------------------------------------");
                Console.WriteLine("| PID  | AT   | BT   | CT   | TAT (CT-AT) | WT (TAT-BT)    |");
                Console.WriteLine("------------------------------------------------------------");
                foreach (var p in result.Processes)
                {
                    Console.WriteLine($"| P{p.PID,-3} | {p.ArrivalTime,-4} | {p.BurstTime,-4} | {p.CompletionTime,-4} | {p.TurnaroundTime,-11} | {p.WaitingTime,-14} |");
                }
                Console.WriteLine("------------------------------------------------------------");
            }

            Console.WriteLine("\n[Performance Metrics]");
            Console.WriteLine($"  * Average Turnaround Time : {result.AverageTurnaroundTime:F2}");
            Console.WriteLine($"  * Average Waiting Time    : {result.AverageWaitingTime:F2}");
            Console.WriteLine($"  * CPU Utilization         : {result.CpuUtilization:F2}%");
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine($"  [Invalid Input] Please enter a valid integer between {min} and {max}.");
            }
        }
    }
}