<script setup lang="ts">
import { computed } from 'vue';
import type { IdentityRole } from '@/types';
import { useI18n } from '@/locales';
import { Shield, Edit, Trash2, Users } from 'lucide-vue-next';

const props = defineProps<{
  roles: IdentityRole[];
}>();

const emit = defineEmits<{
  (e: 'editRole', role: IdentityRole): void;
  (e: 'deleteRole', roleName: string): void;
}>();

const { t } = useI18n();

const CORE_ROLE_NAMES = new Set(['admin', 'hr', 'departmentmanager', 'employee']);

const isLockedCoreRole = (role: IdentityRole) =>
  role.isSystemRequired || CORE_ROLE_NAMES.has((role.name || '').trim().toLowerCase());

const orderedGroups = computed(() => [
  props.roles.filter((r) => r.branch === 'Admin' || r.name === 'Admin'),
  props.roles.filter((r) => r.branch === 'HR' || r.name === 'HR'),
  props.roles.filter((r) => r.branch === 'DepartmentManager'),
  props.roles.filter(
    (r) => (r.branch === 'Employee' || (!r.branch && r.name !== 'Admin')) && r.name !== 'HR'
  ),
].filter((g) => g.length > 0));
</script>

<template>
  <div class="bg-white rounded-2xl p-5 border border-slate-200/80 shadow-xs space-y-4">
    <h2 class="text-sm font-bold text-slate-800 flex items-center gap-2 pb-3 border-b border-slate-100">
      <Shield class="w-4 h-4 text-indigo-600" />
      {{ t('l_roles_list_title') }}
    </h2>

    <div class="space-y-3">
      <div
        v-for="(items, idx) in orderedGroups"
        :key="idx"
        class="rounded-2xl border border-slate-200/80 overflow-hidden divide-y divide-slate-100 bg-white"
      >
        <div
          v-for="r in items"
          :key="r.id"
          class="p-3.5 flex items-start justify-between gap-2 hover:bg-slate-50/70 transition-colors"
        >
          <div class="min-w-0 space-y-1">
            <div class="flex flex-wrap items-center gap-1.5">
              <span class="font-bold text-slate-800 text-xs">{{ r.displayName || r.name }}</span>
              <span class="text-[10px] font-mono px-1.5 py-0.5 rounded bg-slate-100 text-slate-600">
                {{ r.name }}
              </span>
            </div>
            <p v-if="r.description" class="text-[11px] text-slate-500 leading-snug">
              {{ r.description }}
            </p>
            <div class="inline-flex items-center gap-1 text-[10px] text-slate-400 font-medium">
              <Users class="w-3 h-3" />
              <span>{{ r.userCount || 0 }} {{ t('l_accounts_unit') }}</span>
            </div>
          </div>

          <div v-if="!isLockedCoreRole(r)" class="flex items-center gap-1 shrink-0">
            <button
              type="button"
              @click="emit('editRole', r)"
              class="p-1.5 text-slate-400 hover:text-amber-600 hover:bg-amber-50 rounded-lg transition-colors"
              :title="t('b_edit')"
            >
              <Edit class="w-3.5 h-3.5" />
            </button>
            <button
              type="button"
              @click="emit('deleteRole', r.name)"
              class="p-1.5 text-slate-400 hover:text-rose-600 hover:bg-rose-50 rounded-lg transition-colors"
              :title="t('l_delete_this_role')"
            >
              <Trash2 class="w-3.5 h-3.5" />
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
