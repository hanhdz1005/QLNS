<script setup lang="ts">
import { ref, reactive } from 'vue';
import { useAuthStore } from '@/stores/auth';
import { useToastStore } from '@/stores/toast';
import { useI18n } from '@/locales';
import { authApi } from '@/api/auth.api';
import { KeyRound, Eye, EyeOff, LogOut, ShieldCheck } from 'lucide-vue-next';

defineProps<{
  show: boolean;
}>();

const authStore = useAuthStore();
const toastStore = useToastStore();
const { t } = useI18n();

const form = reactive({
  currentPassword: '',
  newPassword: '',
  confirmPassword: '',
});

const showCurrent = ref(false);
const showNew = ref(false);
const showConfirm = ref(false);
const submitting = ref(false);
const errors = reactive<Record<string, string>>({});
const clearErrors = () => Object.keys(errors).forEach((k) => delete errors[k]);

const handleSubmit = async () => {
  clearErrors();
  if (!form.currentPassword) errors.currentPassword = t('e_val_current_pw_required');
  if (!form.newPassword || form.newPassword.length < 6) {
    errors.newPassword = t('e_val_new_pw_min');
  } else if (form.currentPassword && form.newPassword === form.currentPassword) {
    errors.newPassword = t('e_val_new_pw_same');
  }
  if (!form.confirmPassword) {
    errors.confirmPassword = t('e_val_confirm_pw_required');
  } else if (form.newPassword !== form.confirmPassword) {
    errors.confirmPassword = t('e_password_mismatch');
  }
  if (Object.keys(errors).length > 0) return;

  submitting.value = true;
  try {
    const res = await authApi.changePassword({
      currentPassword: form.currentPassword,
      newPassword: form.newPassword,
      confirmPassword: form.confirmPassword,
    });
    if (res.isSuccess) {
      toastStore.success(t('t_password_changed'));
      form.currentPassword = '';
      form.newPassword = '';
      form.confirmPassword = '';
      authStore.markPasswordChanged();
    } else {
      toastStore.error(res.message || t('e_save_failed'));
    }
  } catch (err: unknown) {
    const msg =
      (err as { response?: { data?: { message?: string } } })?.response?.data?.message ||
      t('e_save_failed');
    toastStore.error(msg);
  } finally {
    submitting.value = false;
  }
};
</script>

<template>
  <Teleport to="body">
    <div
      v-if="show"
      class="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 backdrop-blur-xs p-4"
    >
      <div class="bg-white rounded-3xl shadow-2xl border border-slate-200 w-full max-w-md overflow-hidden">
        <div class="bg-gradient-to-r from-indigo-600 to-slate-900 px-6 py-5 text-white flex items-center gap-3">
          <div class="w-11 h-11 rounded-2xl bg-white/15 flex items-center justify-center shrink-0">
            <KeyRound class="w-5 h-5 text-indigo-100" />
          </div>
          <div>
            <h3 class="text-base font-bold">{{ t('l_force_change_pw_title') }}</h3>
            <p class="text-xs text-indigo-200 mt-0.5">{{ authStore.user?.email || authStore.user?.displayName }}</p>
          </div>
        </div>

        <form novalidate @submit.prevent="handleSubmit" class="p-6 space-y-4 text-xs">
          <div class="p-3 rounded-xl bg-amber-50 border border-amber-200 text-amber-800 flex items-start gap-2.5">
            <ShieldCheck class="w-4 h-4 text-amber-600 shrink-0 mt-0.5" />
            <span class="leading-relaxed">{{ t('l_force_change_pw_desc') }}</span>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_current_password') }} <span class="text-rose-500">*</span></label>
            <div class="relative">
              <input
                v-model="form.currentPassword"
                :type="showCurrent ? 'text' : 'password'"
                @input="delete errors.currentPassword"
                :class="[
                  'w-full py-2.5 pl-3 pr-10 rounded-xl border focus:bg-white focus:outline-hidden',
                  errors.currentPassword ? 'bg-rose-50/50 border-rose-400 focus:border-rose-500' : 'bg-slate-50 border-slate-200 focus:border-indigo-500',
                ]"
              />
              <button type="button" @click="showCurrent = !showCurrent" class="absolute right-2.5 top-1/2 -translate-y-1/2 p-1 text-slate-400 hover:text-slate-700">
                <EyeOff v-if="showCurrent" class="w-4 h-4" /><Eye v-else class="w-4 h-4" />
              </button>
            </div>
            <p v-if="errors.currentPassword" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.currentPassword }}</p>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_new_password') }} <span class="text-rose-500">*</span></label>
            <div class="relative">
              <input
                v-model="form.newPassword"
                :type="showNew ? 'text' : 'password'"
                @input="delete errors.newPassword"
                :class="[
                  'w-full py-2.5 pl-3 pr-10 rounded-xl border focus:bg-white focus:outline-hidden',
                  errors.newPassword ? 'bg-rose-50/50 border-rose-400 focus:border-rose-500' : 'bg-slate-50 border-slate-200 focus:border-indigo-500',
                ]"
              />
              <button type="button" @click="showNew = !showNew" class="absolute right-2.5 top-1/2 -translate-y-1/2 p-1 text-slate-400 hover:text-slate-700">
                <EyeOff v-if="showNew" class="w-4 h-4" /><Eye v-else class="w-4 h-4" />
              </button>
            </div>
            <p v-if="errors.newPassword" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.newPassword }}</p>
          </div>

          <div>
            <label class="block font-semibold text-slate-700 mb-1">{{ t('l_confirm_new_password') }} <span class="text-rose-500">*</span></label>
            <div class="relative">
              <input
                v-model="form.confirmPassword"
                :type="showConfirm ? 'text' : 'password'"
                @input="delete errors.confirmPassword"
                :class="[
                  'w-full py-2.5 pl-3 pr-10 rounded-xl border focus:bg-white focus:outline-hidden',
                  errors.confirmPassword ? 'bg-rose-50/50 border-rose-400 focus:border-rose-500' : 'bg-slate-50 border-slate-200 focus:border-indigo-500',
                ]"
              />
              <button type="button" @click="showConfirm = !showConfirm" class="absolute right-2.5 top-1/2 -translate-y-1/2 p-1 text-slate-400 hover:text-slate-700">
                <EyeOff v-if="showConfirm" class="w-4 h-4" /><Eye v-else class="w-4 h-4" />
              </button>
            </div>
            <p v-if="errors.confirmPassword" class="text-[11px] font-medium text-rose-600 mt-1">{{ errors.confirmPassword }}</p>
          </div>

          <div class="pt-2 flex items-center justify-between gap-3">
            <button
              type="button"
              @click="authStore.logout()"
              class="inline-flex items-center gap-1.5 px-3.5 py-2.5 rounded-xl border border-slate-300 text-slate-600 hover:bg-slate-100 font-semibold transition-colors"
            >
              <LogOut class="w-4 h-4" />
              {{ t('b_logout') }}
            </button>
            <button
              type="submit"
              :disabled="submitting"
              class="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white font-semibold shadow-md shadow-indigo-600/20 transition-colors disabled:opacity-50"
            >
              {{ submitting ? t('b_saving') : t('b_change_password_submit') }}
            </button>
          </div>
        </form>
      </div>
    </div>
  </Teleport>
</template>
