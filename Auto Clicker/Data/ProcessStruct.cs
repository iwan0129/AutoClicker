using System;
using System.Diagnostics;

namespace Auto_Clicker.Data
{
    internal enum ProcessAction : int
    {
        SetPriority = 1,
        Kill = 2,
        None = 0
    }

    internal enum ProcessPriority : int
    {
        Normal = 0x00000020,
        Idle = 0x00000040,
        High = 0x00000080,
        Realtime = 0x00000100,
        BelowNormal = 0x00004000,
        AboveNormal = 0x00008000,
        Low = 0x00100000
    }

    [DebuggerDisplay("Name: {Name} | Id: {Id} | Priority: {Priority} | Action: {Action}")]
    internal struct ProcessStruct
    {
        #region Public Constructors

        public ProcessStruct(PROCESSENTRY32 pEntry, IntPtr pHandle, ProcessAction action = ProcessAction.None)
        {
            Name = pEntry.szExeFile;

            Priority = (ProcessPriority)NativeMethods.GetPriorityClass(pHandle);

            Id = (int)pEntry.th32ProcessID;

            Action = action;
        }

        #endregion Public Constructors

        #region Public Properties

        public ProcessAction Action { get; private set; }
        public int Id { get; private set; }
        public string Name { get; private set; }
        public ProcessPriority Priority { get; private set; }

        #endregion Public Properties

        #region Public Methods

        public static bool operator !=(ProcessStruct proc, ProcessStruct _proc)
        {
            return !(proc == _proc);
        }

        public static bool operator ==(ProcessStruct proc, ProcessStruct _proc)
        {
            return proc.Name == _proc.Name && proc.Id == _proc.Id && proc.Priority == _proc.Priority;
        }

        public override bool Equals(object obj)
        {
            return base.Equals(obj);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public void Kill(uint exitCode)
        {
            try
            {
                IntPtr pHandle = NativeMethods.OpenProcess(PROCESS.ALL_ACCESS, false, (uint)Id);

                if (pHandle != IntPtr.Zero)
                {
                    NativeMethods.TerminateProcess(pHandle, exitCode);

                    NativeMethods.CloseHandle(pHandle);
                }
            }
            catch
            {
            }
        }

        public void SetProcessPriority(ProcessPriority priority)
        {
            IntPtr pHandle;

            if ((pHandle = NativeMethods.OpenProcess(PROCESS.ALL_ACCESS, false, (uint)Id)) != IntPtr.Zero)
            {
                NativeMethods.SetPriorityClass(pHandle, PROCESSPRIORITY.BACKGROUND_END);

                NativeMethods.SetPriorityClass(pHandle, (PROCESSPRIORITY)priority);

                NativeMethods.CloseHandle(pHandle);

                Priority = priority;
            }
        }

        public override string ToString()
        {
            return $"Name:{Name},Id:{Id},Action:{(int)Action},Priority:{(int)Priority}";
        }

        #endregion Public Methods
    }
}