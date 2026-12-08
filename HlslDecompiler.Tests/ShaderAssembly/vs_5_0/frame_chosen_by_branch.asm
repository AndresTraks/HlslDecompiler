vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], immediateIndexed
dcl_input v0.xyz
dcl_input v1
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_output o2.xyz
dcl_temps 6
mov o0, v1
dp3 r0.x, v0.xyz, v0.xyz
rsq r0.x, r0.x
mul r0.xyz, r0.xxx, v0.xyz
mul r1.xyz, r0.zxy, cb0[0].yzx
mad r1.xyz, r0.yzx, cb0[0].zxy, -r1.xyz
dp3 r0.w, r1.xyz, r1.xyz
rsq r0.w, r0.w
mul r1.xyz, r0.www, r1.xyz
mul r2.xyz, r0.yzx, r1.zxy
mad r2.xyz, r1.yzx, r0.zxy, -r2.xyz
mul r3.xyz, r0.zxy, cb0[1].yzx
mad r3.xyz, r0.yzx, cb0[1].zxy, -r3.xyz
dp3 r0.w, r3.xyz, r3.xyz
rsq r0.w, r0.w
mul r3.xyz, r0.www, r3.xyz
dp3 r0.w, r0.xyz, cb0[0].xyz
dp3 r1.w, r0.xyz, cb0[1].xyz
lt r0.w, |r0.w|, |r1.w|
movc r2.xyz, r0.www, r2.xyz, r3.xyz
add r4.xyz, -v1.xyz, cb0[2].xyz
dp3 o1.x, r2.xyz, r4.xyz
mul r5.xyz, r0.yzx, r3.zxy
mad r3.xyz, r3.yzx, r0.zxy, -r5.xyz
movc r1.xyz, r0.www, r1.xyz, r3.xyz
dp3 o1.y, r1.xyz, r4.xyz
dp3 o1.z, r0.xyz, r4.xyz
add r3.xyz, -v1.xyz, cb0[3].xyz
dp3 o2.x, r2.xyz, r3.xyz
dp3 o2.y, r1.xyz, r3.xyz
dp3 o2.z, r0.xyz, r3.xyz
ret
