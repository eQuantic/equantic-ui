export {
  box as $eq$box,
  compareTo as $eq$enums$compareTo,
  hasFlag as $eq$enums$hasFlag,
  isDefined as $eq$enums$isDefined,
  name as $eq$enums$name,
  unboxEnum as $eq$enums$unbox,
  values as $eq$enums$values,
  isBoxOf as $eq$isBox,
  unbox as $eq$unbox,
  unboxTo as $eq$unboxTo,
} from '../utils/box';
export { toLower as $eq$text$toLower, toUpper as $eq$text$toUpper } from '../utils/casing';
export {
  closing as $eq$closing,
  closingLike as $eq$closingLike,
  sameClosure as $eq$sameClosure,
  statics as $eq$statics,
} from '../utils/closures';
export {
  add as $eq$collections$add,
  clear as $eq$collections$clear,
  contains as $eq$collections$contains,
  count as $eq$collections$count,
  item as $eq$collections$item,
  linkedList as $eq$collections$linkedList,
  linkedListNode as $eq$collections$linkedListNode,
  pairComparer as $eq$collections$pairComparer,
  queue as $eq$collections$queue,
  remove as $eq$collections$remove,
  sameItem as $eq$collections$sameItem,
  setAdd as $eq$collections$setAdd,
  setItem as $eq$collections$setItem,
  stack as $eq$collections$stack,
  hydratedLinkedList as $eq$hydrate$linkedList,
  hydratedQueue as $eq$hydrate$queue,
  hydratedStack as $eq$hydrate$stack,
  zip as $eq$zip,
} from '../utils/collections';
export { str as $eq$str } from '../utils/culture';
export {
  dictionary as $eq$collections$dictionary,
  pair as $eq$collections$pair,
} from '../utils/dictionary';
export {
  declaredNames as $eq$enums$names,
  parse as $eq$enums$parse,
  text as $eq$enums$text,
  tryParse as $eq$enums$tryParse,
  zero as $eq$enums$zero,
} from '../utils/enums';
export {
  equals as $eq$equals,
  equalsGroup as $eq$equalsGroup,
  equalsInstance as $eq$equalsInstance,
} from '../utils/equals';
export {
  delegateTarget as $eq$delegateTarget,
  Exception as $eq$exceptions$Exception,
  bases as $eq$exceptions$bases,
  construct as $eq$exceptions$construct,
  create as $eq$exceptions$create,
  filter as $eq$exceptions$filter,
  is as $eq$exceptions$is,
  exception as $eq$exceptions$of,
  raise as $eq$exceptions$raise,
  thrown as $eq$exceptions$thrown,
  typeInitialization as $eq$exceptions$typeInitialization,
  receiver as $eq$receiver,
} from '../utils/exceptions';
export {
  throwIfEqual as $eq$guard$throwIfEqual,
  throwIfGreaterThan as $eq$guard$throwIfGreaterThan,
  throwIfGreaterThanOrEqual as $eq$guard$throwIfGreaterThanOrEqual,
  throwIfLessThan as $eq$guard$throwIfLessThan,
  throwIfLessThanOrEqual as $eq$guard$throwIfLessThanOrEqual,
  throwIfNegative as $eq$guard$throwIfNegative,
  throwIfNegativeCount as $eq$guard$throwIfNegativeCount,
  throwIfNegativeOrZero as $eq$guard$throwIfNegativeOrZero,
  throwIfNotEqual as $eq$guard$throwIfNotEqual,
  throwIfNull as $eq$guard$throwIfNull,
  throwIfNullOrEmpty as $eq$guard$throwIfNullOrEmpty,
  throwIfNullOrWhiteSpace as $eq$guard$throwIfNullOrWhiteSpace,
  throwIfZero as $eq$guard$throwIfZero,
} from '../utils/guards';
export {
  hashCombine as $eq$hash$combine,
  hashFields as $eq$hash$fields,
  hashGroup as $eq$hash$group,
  identityHash as $eq$hash$identity,
  instanceHash as $eq$hash$instance,
  hash as $eq$hash$of,
} from '../utils/hash';
export {
  hashSet as $eq$collections$hashSet,
  hashSetOf as $eq$collections$hashSetOf,
  hydratedSet as $eq$hydrate$set,
} from '../utils/hash-set';
export { hydrate as $eq$hydrate, nestedSpec as $eq$nestedSpec } from '../utils/hydrate';
export {
  enumRestorer as $eq$hydrate$enum,
  enumLongRestorer as $eq$hydrate$enumLong,
  longRestorer as $eq$hydrate$long,
  singleRestorer as $eq$hydrate$single,
} from '../utils/hydrate-scalars';
export {
  equatable as $eq$collections$equatable,
  equatableCall as $eq$collections$equatableCall,
  memberEquality as $eq$collections$memberEquality,
  sameGeneric as $eq$collections$sameGeneric,
  sameKey as $eq$collections$sameKey,
  tupleEquality as $eq$collections$tupleEquality,
  equalsOwn as $eq$equalsOwn,
  equalsOwnGeneric as $eq$equalsOwnGeneric,
} from '../utils/key-equality';
export {
  addRange as $eq$collections$addRange,
  arrayClear as $eq$collections$arrayClear,
  arrayFind as $eq$collections$arrayFind,
  arrayFindIndex as $eq$collections$arrayFindIndex,
  arrayFindLast as $eq$collections$arrayFindLast,
  arrayFindLastIndex as $eq$collections$arrayFindLastIndex,
  arrayIndexOf as $eq$collections$arrayIndexOf,
  arrayLastIndexOf as $eq$collections$arrayLastIndexOf,
  arrayResize as $eq$collections$arrayResize,
  arrayReverse as $eq$collections$arrayReverse,
  arraySort as $eq$collections$arraySort,
  arraySortBy as $eq$collections$arraySortBy,
  binarySearch as $eq$collections$binarySearch,
  comparerOrder as $eq$collections$comparerOrder,
  copyRangeTo as $eq$collections$copyRangeTo,
  copyTo as $eq$collections$copyTo,
  find as $eq$collections$find,
  findIndex as $eq$collections$findIndex,
  findLast as $eq$collections$findLast,
  findLastIndex as $eq$collections$findLastIndex,
  indexOf as $eq$collections$indexOf,
  insertRange as $eq$collections$insertRange,
  lastIndexOf as $eq$collections$lastIndexOf,
  listCapacity as $eq$collections$listCapacity,
  listCopy as $eq$collections$listCopy,
  getRange as $eq$collections$listGetRange,
  insert as $eq$collections$listInsert,
  removeAt as $eq$collections$listRemoveAt,
  removeRange as $eq$collections$listRemoveRange,
  listReverse as $eq$collections$listReverse,
  listSort as $eq$collections$listSort,
  listSortBy as $eq$collections$listSortBy,
  order as $eq$collections$order,
  removeAll as $eq$collections$removeAll,
  stringOrder as $eq$collections$stringOrder,
} from '../utils/list';
export {
  listAdd as $eq$collections$listAdd,
  listClear as $eq$collections$listClear,
  listForEach as $eq$collections$listForEach,
  listSet as $eq$collections$listSet,
  listWalk as $eq$collections$listWalk,
  sequenceWalk as $eq$collections$sequenceWalk,
} from '../utils/list-version';
export { and as $eq$logic$and, or as $eq$logic$or } from '../utils/logic';
export { long as $eq$num$long } from '../utils/long';
export {
  anonymousObject as $eq$anonymous,
  held as $eq$held,
  asReference as $eq$reference,
} from '../utils/marks';
export {
  liftArith as $eq$nullable$arith,
  liftCmp as $eq$nullable$cmp,
  liftUnary as $eq$nullable$unary,
  unwrap as $eq$nullable$value,
} from '../utils/nullable';
export { origin as $eq$origin } from '../utils/origin';
export {
  mapGet as $eq$mapGet,
  mapSet as $eq$mapSet,
  abs as $eq$num$abs,
  absLong as $eq$num$absLong,
  addInt as $eq$num$addInt,
  addLong as $eq$num$addLong,
  checked as $eq$num$checked,
  copySign as $eq$num$copySign,
  copySignLong as $eq$num$copySignLong,
  divRem as $eq$num$divRem,
  divRemLong as $eq$num$divRemLong,
  intDiv as $eq$num$intDiv,
  intRem as $eq$num$intRem,
  longDiv as $eq$num$longDiv,
  longRem as $eq$num$longRem,
  saturate as $eq$num$saturate,
  saturateLong as $eq$num$saturateLong,
  saturateUnsigned as $eq$num$saturateUnsigned,
  singleFromLong as $eq$num$singleFromLong,
  substring as $eq$text$substring,
} from '../utils/overflow';
export {
  aligned as $eq$text$aligned,
  collectionText as $eq$text$collection,
  textGroup as $eq$text$group,
  membersText as $eq$text$members,
  pairText as $eq$text$pair,
  pairTextGroup as $eq$text$pairGroup,
  plain as $eq$text$plain,
  recordText as $eq$text$record,
  recordTextGroup as $eq$text$recordGroup,
  tupleText as $eq$text$tuple,
  tupleTextGroup as $eq$text$tupleGroup,
} from '../utils/plain-text';
export { double as $eq$num$double, single as $eq$num$single } from '../utils/real-text';
export {
  round as $eq$math$round,
  roundSingle as $eq$math$roundSingle,
  roundSingleWithMode as $eq$math$roundSingleWithMode,
  roundWithMode as $eq$math$roundWithMode,
} from '../utils/rounding';
export {
  implementsInterface as $eq$types$implements,
  saysItIs as $eq$types$is,
  named as $eq$types$named,
  of as $eq$types$of,
  same as $eq$types$same,
} from '../utils/runtime-types';
export {
  provideService as $eq$services$provide,
  resolveService as $eq$services$resolve,
} from '../utils/services';
export { slice as $eq$slice } from '../utils/slice';
export {
  compareTo as $eq$text$compareTo,
  contains as $eq$text$contains,
  endsWith as $eq$text$endsWith,
  indexOf as $eq$text$indexOf,
  indexOfChar as $eq$text$indexOfChar,
  instanceEquals as $eq$text$instanceEquals,
  lastIndexOf as $eq$text$lastIndexOf,
  lastIndexOfChar as $eq$text$lastIndexOfChar,
  replace as $eq$text$replace,
  startsWith as $eq$text$startsWith,
} from '../utils/string-search';
export {
  chars as $eq$text$chars,
  compare as $eq$text$compare,
  compareRange as $eq$text$compareRange,
  compareRangeBy as $eq$text$compareRangeBy,
  equals as $eq$text$equals,
  join as $eq$text$join,
  joinRange as $eq$text$joinRange,
} from '../utils/string-statics';
export {
  nextTextElementLength as $eq$text$nextTextElementLength,
  textElementStarts as $eq$text$textElementStarts,
} from '../utils/text-elements';
export { twinJson as $eq$json } from '../utils/twin-json';
export {
  fixedSize as $eq$collections$fixedSize,
  isReadOnly as $eq$collections$isReadOnly,
} from '../utils/view';
export {
  hasNonWhiteSpace as $eq$text$hasNonWhiteSpace,
  isWhiteSpace as $eq$text$isWhiteSpace,
  trim as $eq$text$trim,
  trimEnd as $eq$text$trimEnd,
  trimStart as $eq$text$trimStart,
} from '../utils/white-space';
export { withPatch as $eq$withPatch } from '../utils/with-patch';
