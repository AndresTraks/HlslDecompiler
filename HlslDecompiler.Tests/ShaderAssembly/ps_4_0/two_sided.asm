ps_4_0
dcl_constantbuffer CB0[2], immediateIndexed
dcl_input_ps linear v0.xyz
dcl_input_ps linear v1.xyz
dcl_input_ps linear v2.xyz
dcl_output o0
dcl_temps 2
dp3 r0.x, v0.xyz, v0.xyz
rsq r0.x, r0.x
mul r0.xyz, r0.xxx, v0.xyz
add r1.xyz, -v1.xyz, cb0[1].xyz
dp3 r0.w, -r1.xyz, v0.xyz
ge r0.w, r0.w, l(0)
movc r0.xyz, r0.www, -r0.xyz, r0.xyz
dp3_sat r0.x, r0.xyz, -cb0[0].xyz
mul o0.xyz, r0.xxx, v2.xyz
mov o0.w, l(1)
ret
