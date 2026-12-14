import type { LocaleSchema } from '../vi';
import { navigation } from './navigation';
import { buttons } from './buttons';
import { labels } from './labels';
import { status } from './status';
import { toast } from './toast';
import { errors } from './errors';
import { face } from './face';
import { overtime } from './overtime';
import { settings } from './settings';

export const en: LocaleSchema = {
  ...navigation,
  ...buttons,
  ...labels,
  ...status,
  ...toast,
  ...errors,
  ...face,
  ...overtime,
  ...settings,
};
