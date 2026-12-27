vs_4_0
dcl_constantbuffer CB0[196], dynamicIndexed
dcl_input v0
dcl_input v1.xyz
dcl_input v2
dcl_input v3.xyz
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_temps 4
add r0.x, -v3.x, l(1)
add r0.x, r0.x, -v3.y
add r0.x, r0.x, -v3.z
ishl r1, v2, l(2)
mul r2, v3.y, cb0[r1.y + 3]
mad r2, cb0[r1.x + 3], v3.x, r2
mad r2, cb0[r1.z + 3], v3.z, r2
mad r2, cb0[r1.w + 3], r0.x, r2
dp4 r2.w, v0, r2
mul r3, v3.y, cb0[r1.y]
mad r3, cb0[r1.x], v3.x, r3
mad r3, cb0[r1.z], v3.z, r3
mad r3, cb0[r1.w], r0.x, r3
dp4 r2.x, v0, r3
dp3 o1.x, v1.xyz, r3.xyz
mul r3, v3.y, cb0[r1.y + 1]
mad r3, cb0[r1.x + 1], v3.x, r3
mad r3, cb0[r1.z + 1], v3.z, r3
mad r3, cb0[r1.w + 1], r0.x, r3
dp4 r2.y, v0, r3
dp3 o1.y, v1.xyz, r3.xyz
mul r3, v3.y, cb0[r1.y + 2]
mad r3, cb0[r1.x + 2], v3.x, r3
mad r3, cb0[r1.z + 2], v3.z, r3
mad r0, cb0[r1.w + 2], r0.x, r3
dp4 r2.z, v0, r0
dp3 o1.z, v1.xyz, r0.xyz
dp4 o0.x, r2, cb0[192]
dp4 o0.y, r2, cb0[193]
dp4 o0.z, r2, cb0[194]
dp4 o0.w, r2, cb0[195]
ret
