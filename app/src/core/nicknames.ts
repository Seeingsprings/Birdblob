export const maxNicknameLength=16;

export function cleanNickname(value:unknown):string|undefined{
  return typeof value==='string'?value.trim().slice(0,maxNicknameLength)||undefined:undefined;
}
