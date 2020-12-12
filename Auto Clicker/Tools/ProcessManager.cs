using Auto_Clicker.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Auto_Clicker.Tools
{
    internal delegate void OnUpdatedProcs(ICollection<ProcessStruct> procs);

    internal class ProcessManager : IDisposable
    {
        private List<ProcessStruct> CurrentProcs;

        private bool Disposed;

        public ProcessManager()
        {
            CurrentProcs = new List<ProcessStruct>();
        }

        ~ProcessManager()
        {
            Dispose(false);
        }

        public event OnUpdatedProcs OnUpdatedProcs;

        public bool Running { get; private set; }

        private void TaskMgr()
        {
            try
            {
                List<ProcessStruct> procs = new List<ProcessStruct>();

                bool GetActiveProcs()
                {
                    IntPtr hSnapshot = NativeMethods.CreateToolhelp32Snapshot(TH32CS.SNAPPROCESS, 0);

                    if (hSnapshot != IntPtr.Zero)
                    {
                        PROCESSENTRY32 pEntry = new PROCESSENTRY32((uint)Marshal.SizeOf(typeof(PROCESSENTRY32)));

                        do
                        {
                            if (pEntry.szExeFile?.Contains(".exe") ?? false)
                            {
                                IntPtr pHandle = NativeMethods.OpenProcess(PROCESS.ALL_ACCESS, false, pEntry.th32ProcessID);

                                if (pHandle != IntPtr.Zero)
                                {
                                    pEntry.szExeFile = pEntry.szExeFile.Replace(".exe", null);

                                    procs.Add(new ProcessStruct(pEntry, pHandle));

                                    NativeMethods.CloseHandle(pHandle);
                                }
                            }
                        }
                        while (NativeMethods.Process32Next(hSnapshot, ref pEntry));

                        NativeMethods.CloseHandle(hSnapshot);

                        return true;
                    }

                    return false;
                }

                bool UpdateList()
                {
                    bool updated = false;

                    using IEnumerator<ProcessStruct> currProcs = ((IEnumerable<ProcessStruct>)CurrentProcs.Where(_proc => !procs.Contains(_proc)).ToArray()).GetEnumerator();

                    using IEnumerator<ProcessStruct> newProcs = procs.Where(_proc => !CurrentProcs.Contains(_proc)).GetEnumerator();

                    bool nextProc;

                    bool _nextProc;

                    do
                    {
                        nextProc = currProcs.MoveNext();

                        _nextProc = newProcs.MoveNext();

                        if (nextProc)
                        {
                            CurrentProcs.Remove(currProcs.Current);
                        }

                        if (_nextProc)
                        {
                            CurrentProcs.Add(newProcs.Current);
                        }

                        if (!updated && (nextProc || _nextProc))
                        {
                            updated = true;
                        }
                    } while (nextProc || _nextProc);

                    return updated;
                }

                while (Running)
                {
                    if (GetActiveProcs())
                    {
                        if (UpdateList())
                        {
                            OnUpdatedProcs?.BeginInvoke(CurrentProcs, null, null);
                        }

                        procs.Clear();
                    }

                    Thread.Sleep(1000);
                }
            }
            catch
            {
            }
        }

        protected void Dispose(bool Dispose)
        {
            if (!Disposed)
            {
                Disposed = true;

                Running = false;

                if (Dispose)
                {
                    if (CurrentProcs.Count > 0)
                    {
                        CurrentProcs.Clear();
                    }
                }

                CurrentProcs = null;
            }
        }

        public void Dispose()
        {
            Dispose(true);

            GC.SuppressFinalize(this);
        }

        public void Start()
        {
            if (!Running)
            {
                Running = true;

                Thread taskmgrThread = new Thread(TaskMgr)
                {
                    IsBackground = true,
                    Priority = ThreadPriority.BelowNormal
                };

                taskmgrThread.Start();
            }
        }

        public void Stop()
        {
            Running = false;

            if (CurrentProcs.Count > 0)
            {
                CurrentProcs.Clear();
            }
        }
    }
}