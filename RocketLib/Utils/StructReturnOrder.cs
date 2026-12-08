using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using HarmonyLib;

namespace RocketLib.Utils
{
    internal static class StructReturnOrder
    {
        private struct ReturnOrderProbe
        {
            public const long Mark = 0x0123456789ABCDEFL;

            public long A;
            public long B;
            public long C;

            public ReturnOrderProbe Made()
            {
                ReturnOrderProbe made;
                made.A = Mark;
                made.B = Mark;
                made.C = Mark;
                return made;
            }
        }

        internal static void Correct(string harmonyId)
        {
            // The game's Mono passes an instance method's return buffer before this, but on Windows the MonoMod inside Harmony assumes this first,
            // so a patch on a method returning a struct of other than 1, 2, 4 or 8 bytes gets the return buffer as its instance and writes its result over the real one, crashing the game.
            try
            {
                BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
                Type tripleType = typeof(Harmony).Assembly.GetType("MonoMod.Core.Platforms.PlatformTriple", true);
                object triple = tripleType.GetProperty("Current", any).GetValue(null, null);
                FieldInfo abiField = tripleType.GetField("<Abi>k__BackingField", any);
                object abi = abiField.GetValue(triple);
                MethodInfo classify = abi.GetType().GetMethod("Classify", any, null, new[] { typeof(Type), typeof(bool) }, null);
                // Only structs MonoMod returns through a hidden buffer are affected; where it returns the 24-byte probe in registers (Linux), nothing below runs.
                if (classify.Invoke(abi, new object[] { typeof(ReturnOrderProbe), true }).ToString() == "ByReference")
                {
                    // Probe Mono's real order: call Made through a raw function pointer with two buffers as its arguments,
                    // and Mono writes the result into whichever one it takes as the return buffer.
                    Type[] pointers = { typeof(IntPtr), typeof(IntPtr) };
                    DynamicMethod call = new DynamicMethod("ReturnOrderProbe", typeof(void), pointers, typeof(StructReturnOrder).Module, true);
                    ILGenerator il = call.GetILGenerator();
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Ldftn, typeof(ReturnOrderProbe).GetMethod("Made"));
                    // Unity's Mono throws from EmitCalli in a DynamicMethod whose module isn't a ModuleBuilder; a signature with no module works.
                    SignatureHelper signature = SignatureHelper.GetMethodSigHelper(null, CallingConventions.Standard, typeof(void));
                    signature.AddArguments(pointers, null, null);
                    il.Emit(OpCodes.Calli, signature);
                    il.Emit(OpCodes.Ret);
                    Action<IntPtr, IntPtr> probe = (Action<IntPtr, IntPtr>)call.CreateDelegate(typeof(Action<IntPtr, IntPtr>));

                    const int probeBytes = 24;
                    const long firstPattern = 0x1111111111111111L, secondPattern = 0x2222222222222222L;
                    bool inFirst = true, inSecond = true, firstKept = true, secondKept = true;
                    IntPtr first = Marshal.AllocHGlobal(probeBytes);
                    IntPtr second = Marshal.AllocHGlobal(probeBytes);
                    try
                    {
                        for (int offset = 0; offset < probeBytes; offset += 8)
                        {
                            Marshal.WriteInt64(first, offset, firstPattern);
                            Marshal.WriteInt64(second, offset, secondPattern);
                        }
                        probe(first, second);
                        for (int offset = 0; offset < probeBytes; offset += 8)
                        {
                            long inFirstSlot = Marshal.ReadInt64(first, offset), inSecondSlot = Marshal.ReadInt64(second, offset);
                            inFirst &= inFirstSlot == ReturnOrderProbe.Mark;
                            inSecond &= inSecondSlot == ReturnOrderProbe.Mark;
                            firstKept &= inFirstSlot == firstPattern;
                            secondKept &= inSecondSlot == secondPattern;
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(first);
                        Marshal.FreeHGlobal(second);
                    }

                    // The result landing in the first buffer means Mono passes the return buffer before this; landing in neither or both settles nothing.
                    bool bufferFirst = inFirst && secondKept;
                    if (bufferFirst != (inSecond && firstKept))
                    {
                        // Read MonoMod's assumed order, and swap ThisPointer and ReturnBuffer in it when it disagrees with Mono's.
                        FieldInfo orderField = abi.GetType().GetField("<ArgumentOrder>k__BackingField", any);
                        object order = orderField.GetValue(abi);
                        Array kinds = (Array)order.GetType().GetMethod("ToArray", Type.EmptyTypes).Invoke(order, null);
                        int thisAt = -1, bufferAt = -1;
                        for (int i = 0; i < kinds.Length; i++)
                        {
                            string kind = kinds.GetValue(i).ToString();
                            if (kind == "ThisPointer")
                            {
                                thisAt = i;
                            }
                            else if (kind == "ReturnBuffer")
                            {
                                bufferAt = i;
                            }
                        }
                        if (thisAt >= 0 && bufferAt >= 0 && (bufferAt < thisAt) != bufferFirst)
                        {
                            object thisKind = kinds.GetValue(thisAt);
                            kinds.SetValue(kinds.GetValue(bufferAt), thisAt);
                            kinds.SetValue(thisKind, bufferAt);
                            orderField.SetValue(abi, Activator.CreateInstance(orderField.FieldType, kinds));
                            abiField.SetValue(triple, abi);

                            // Patches made before RocketLib loaded were built with the wrong order; patching each again with no patch methods rebuilds it through the corrected one.
                            Harmony rebuilder = new Harmony(harmonyId);
                            foreach (MethodBase patched in Harmony.GetAllPatchedMethods())
                            {
                                MethodInfo method = patched as MethodInfo;
                                if (method != null && !method.IsStatic && classify.Invoke(abi, new object[] { method.ReturnType, true }).ToString() == "ByReference")
                                {
                                    rebuilder.Patch(method);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                RocketMain.Logger.Warning("Harmony patches on methods returning larger structs may crash the game on this platform: " + ex.Message);
            }
        }
    }
}
