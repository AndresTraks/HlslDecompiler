vs_4_0
dcl_constantbuffer CB0[6], immediateIndexed
dcl_input v0
dcl_input v1.xyz
dcl_output_siv o0, position
dcl_output o1
dcl_temps 1
dp4 o0.x, v0, cb0[0]
dp4 o0.y, v0, cb0[1]
dp4 o0.z, v0, cb0[2]
dp4 o0.w, v0, cb0[3]
add r0.xyz, -v0.xyz, cb0[5].xyz
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mad r0.xyz, r0.xyz, r0.www, cb0[4].xyz
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul r0.xyz, r0.www, r0.xyz
dp3 r0.x, v1.xyz, r0.xyz
log r0.y, r0.x
mul r0.y, r0.y, cb0[5].w
exp r0.y, r0.y
dp3 r0.z, v1.xyz, cb0[4].xyz
ge r0.xw, r0.xz, l(0, 0, 0, 0)
max o1.y, r0.z, l(0)
and r0.x, r0.w, r0.x
and o1.z, r0.y, r0.x
mov o1.xw, l(1, 0, 0, 1)
ret
