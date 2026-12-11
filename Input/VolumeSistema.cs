// MIT License
//
// Copyright (c) 2026 DisabiliCristiani <disabilicristiani@gmail.com> - Fate del bene e pregate
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System;
using System.Runtime.InteropServices;

namespace Input
{
    // =============================================================
    // VOLUME DI SISTEMA (Windows Core Audio)
    // =============================================================
    //
    // .NET non espone un modo diretto per leggere il volume/mute
    // "hardware" di Windows: bisogna passare dalle API COM Core Audio
    // (MMDeviceEnumerator / IAudioEndpointVolume). Qui dichiariamo solo
    // le interfacce COM minime che servono, con l'ordine dei metodi
    // nella vtable identico a quello reale (mmdeviceapi.h /
    // endpointvolume.h): anche i metodi che non chiamiamo mai vanno
    // dichiarati PRIMA di quelli che ci servono, altrimenti la chiamata
    // andrebbe a finire sul metodo sbagliato.
    //
    // Usata da FormESTRATTI per disabilitare/interrompere il suffragio
    // automatico quando il volume di Windows è mutato o a zero.
    // =============================================================
    internal static class VolumeSistema
    {
        private enum EDataFlow
        {
            eRender,
            eCapture,
            eAll,
        }

        private enum ERole
        {
            eConsole,
            eMultimedia,
            eCommunications,
        }

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject
        {
        }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int EnumAudioEndpoints(EDataFlow dataFlow, int dwStateMask, out IntPtr ppDevices);

            int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppEndpoint);

            // Gli altri metodi (GetDevice, Register/UnregisterEndpointNotificationCallback)
            // non ci servono e non vengono dichiarati: non li chiamiamo mai.
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);

            // OpenPropertyStore/GetId/GetState non ci servono.
        }

        [ComImport]
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr pNotify);

            int UnregisterControlChangeNotify(IntPtr pNotify);

            int GetChannelCount(out int pnChannelCount);

            int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);

            int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);

            int GetMasterVolumeLevel(out float pfLevelDB);

            int GetMasterVolumeLevelScalar(out float pfLevel);

            int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);

            int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);

            int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);

            int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);

            int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);

            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);

            // Gli ultimi metodi (GetVolumeStepInfo, VolumeStepUp/Down,
            // QueryHardwareSupport, GetVolumeRange) non ci servono.
        }

        private const int ClsctxInprocServer = 0x1;

        // True se il dispositivo audio di riproduzione predefinito di
        // Windows risulta mutato oppure ha il volume master a zero.
        // In caso di qualunque errore (nessun dispositivo audio, API
        // non disponibile, ecc.) restituisce false: preferiamo non
        // bloccare l'applicazione per un problema nella semplice
        // LETTURA dello stato del volume.
        public static bool MutoOZero()
        {
            object? enumeratorObj = null;
            IMMDevice? device = null;
            object? volumeObj = null;

            try
            {
                enumeratorObj = new MMDeviceEnumeratorComObject();
                var enumerator = (IMMDeviceEnumerator)enumeratorObj;

                int hr = enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out device);

                if (hr != 0 || device == null)
                {
                    return false;
                }

                Guid iidAudioEndpointVolume = typeof(IAudioEndpointVolume).GUID;

                hr = device.Activate(ref iidAudioEndpointVolume, ClsctxInprocServer, IntPtr.Zero, out volumeObj);

                if (hr != 0 || volumeObj == null)
                {
                    return false;
                }

                var volumeCtrl = (IAudioEndpointVolume)volumeObj;

                volumeCtrl.GetMute(out bool mutato);
                volumeCtrl.GetMasterVolumeLevelScalar(out float livello);

                return mutato || livello <= 0f;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Errore lettura volume di sistema: " + ex.Message);
                return false;
            }
            finally
            {
                if (volumeObj != null && Marshal.IsComObject(volumeObj))
                {
                    Marshal.ReleaseComObject(volumeObj);
                }

                if (device != null && Marshal.IsComObject(device))
                {
                    Marshal.ReleaseComObject(device);
                }

                if (enumeratorObj != null && Marshal.IsComObject(enumeratorObj))
                {
                    Marshal.ReleaseComObject(enumeratorObj);
                }
            }
        }
    }
}
