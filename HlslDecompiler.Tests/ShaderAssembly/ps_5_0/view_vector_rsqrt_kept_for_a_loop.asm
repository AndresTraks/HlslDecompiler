ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], dynamicIndexed
dcl_input_ps linear v0.xyz
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 5
dp3 r0.x, v1.xyz, v1.xyz
rsq r0.x, r0.x
mul r0.xyz, r0.xxx, v1.xyz
add r1.xyz, -v0.xyz, cb0[0].xyz
dp3 r0.w, r1.xyz, r1.xyz
rsq r0.w, r0.w
mul r2.xyz, r0.www, r1.xyz
dp3_sat r1.w, r0.xyz, r2.xyz
mov r3.xyz, l(0, 0, 0, 0)
mov r2.w, l(0)
loop
uge r3.w, r2.w, cb0[0].w
breakc_nz r3.w
add r4.xyz, -v0.xyz, cb0[r2.w + 1].xyz
dp3 r3.w, r4.xyz, r4.xyz
sqrt r3.w, r3.w
div r4.xyz, r4.xyz, r3.www
mad r4.xyz, r1.xyz, r0.www, r4.xyz
dp3 r4.w, r4.xyz, r4.xyz
rsq r4.w, r4.w
mul r4.xyz, r4.www, r4.xyz
dp3_sat r4.w, r2.xyz, r4.xyz
dp3_sat r4.x, r0.xyz, r4.xyz
mul r4.x, r4.x, r4.w
mul r4.x, r1.w, r4.x
mad r3.xyz, r4.xxx, r3.www, r3.xyz
iadd r2.w, r2.w, l(1)
endloop
mov o0.xyz, r3.xyz
mov o0.w, l(1)
ret
