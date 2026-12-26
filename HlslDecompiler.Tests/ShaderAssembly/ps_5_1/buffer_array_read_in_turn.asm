ps_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_constantbuffer CB1[2], immediateIndexed
dcl_constantbuffer CB2[2], immediateIndexed
dcl_constantbuffer CB3[2], immediateIndexed
dcl_input_ps linear v0.xyz
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 4
add r0.xyz, -v0.xyz, cb0[0].xyz
dp3 r0.w, r0.xyz, r0.xyz
sqrt r1.x, r0.w
div r1.x, r1.x, cb0[0].w
add_sat r1.x, -r1.x, l(1)
mul r1.xyz, r1.xxx, cb0[1].xyz
dp3 r1.w, v1.xyz, v1.xyz
rsq r1.w, r1.w
mul r2.xyz, r1.www, v1.xyz
rsq r0.w, r0.w
mul r0.xyz, r0.www, r0.xyz
dp3_sat r0.x, r2.xyz, r0.xyz
add r0.yzw, -v0.xyz, cb1[0].xyz
dp3 r1.w, r0.yzw, r0.yzw
sqrt r2.w, r1.w
div r2.w, r2.w, cb1[0].w
add_sat r2.w, -r2.w, l(1)
mul r3.xyz, r2.www, cb1[1].xyz
rsq r1.w, r1.w
mul r0.yzw, r0.yzw, r1.www
dp3_sat r0.y, r2.xyz, r0.yzw
mul r0.yzw, r0.yyy, r3.xyz
mad r0.xyz, r1.xyz, r0.xxx, r0.yzw
add r1.xyz, -v0.xyz, cb2[0].xyz
dp3 r0.w, r1.xyz, r1.xyz
sqrt r1.w, r0.w
div r1.w, r1.w, cb2[0].w
add_sat r1.w, -r1.w, l(1)
mul r3.xyz, r1.www, cb2[1].xyz
rsq r0.w, r0.w
mul r1.xyz, r0.www, r1.xyz
dp3_sat r0.w, r2.xyz, r1.xyz
mad r0.xyz, r3.xyz, r0.www, r0.xyz
add r1.xyz, -v0.xyz, cb3[0].xyz
dp3 r0.w, r1.xyz, r1.xyz
sqrt r1.w, r0.w
div r1.w, r1.w, cb3[0].w
add_sat r1.w, -r1.w, l(1)
mul r3.xyz, r1.www, cb3[1].xyz
rsq r0.w, r0.w
mul r1.xyz, r0.www, r1.xyz
dp3_sat r0.w, r2.xyz, r1.xyz
mad o0.xyz, r3.xyz, r0.www, r0.xyz
mov o0.w, l(1)
ret
