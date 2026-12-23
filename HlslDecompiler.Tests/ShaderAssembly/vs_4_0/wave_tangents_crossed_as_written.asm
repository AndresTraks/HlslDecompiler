vs_4_0
dcl_constantbuffer CB0[9], immediateIndexed
dcl_input v0.xyz
dcl_input v1.xy
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_output o2.xy
dcl_temps 10
div r0.x, l(6.28318548), cb0[5].w
div r0.y, l(9.80000019), r0.x
sqrt r0.y, r0.y
dp2 r0.z, cb0[5].xy, cb0[5].xy
rsq r0.z, r0.z
mul r0.zw, r0.zz, cb0[5].xy
dp2 r1.x, r0.zw, v0.xz
mad r0.y, -r0.y, cb0[4].x, r1.x
mul r0.y, r0.y, r0.x
div r0.x, cb0[5].z, r0.x
sincos r1.x, r2.x, r0.y
mul r1.yz, r0.xx, r0.zw
mul r3.y, r0.x, r1.x
mul r3.xz, r2.xx, r1.yz
add r1.yzw, r3.xyz, v0.xyz
div r0.x, l(6.28318548), cb0[6].w
div r0.y, l(9.80000019), r0.x
sqrt r0.y, r0.y
dp2 r2.y, cb0[6].xy, cb0[6].xy
rsq r2.y, r2.y
mul r2.yz, r2.yy, cb0[6].xy
dp2 r2.w, r2.yz, v0.xz
mad r0.y, -r0.y, cb0[4].x, r2.w
mul r0.y, r0.y, r0.x
div r0.x, cb0[6].z, r0.x
sincos r3.x, r4.x, r0.y
mul r3.yz, r0.xx, r2.yz
mul r5.y, r0.x, r3.x
mul r5.xz, r4.xx, r3.yz
add r1.yzw, r1.yzw, r5.xyz
div r0.x, l(6.28318548), cb0[7].w
div r0.y, l(9.80000019), r0.x
sqrt r0.y, r0.y
dp2 r2.w, cb0[7].xy, cb0[7].xy
rsq r2.w, r2.w
mul r3.yz, r2.ww, cb0[7].xy
dp2 r2.w, r3.yz, v0.xz
mad r0.y, -r0.y, cb0[4].x, r2.w
mul r0.y, r0.y, r0.x
div r0.x, cb0[7].z, r0.x
sincos r5.x, r6.x, r0.y
mul r4.yz, r0.xx, r3.yz
mul r7.y, r0.x, r5.x
mul r7.xz, r6.xx, r4.yz
add r1.yzw, r1.yzw, r7.xyz
div r0.x, l(6.28318548), cb0[8].w
div r0.y, l(9.80000019), r0.x
sqrt r0.y, r0.y
dp2 r2.w, cb0[8].xy, cb0[8].xy
rsq r2.w, r2.w
mul r4.yz, r2.ww, cb0[8].xy
dp2 r2.w, r4.yz, v0.xz
mad r0.y, -r0.y, cb0[4].x, r2.w
mul r0.y, r0.y, r0.x
div r0.x, cb0[8].z, r0.x
sincos r7.x, r8.x, r0.y
mul r5.yz, r0.xx, r4.yz
mul r9.y, r0.x, r7.x
mul r9.xz, r8.xx, r5.yz
add r9.xyz, r1.yzw, r9.xyz
mov r9.w, l(1)
dp4 o0.x, r9, cb0[0]
dp4 o0.y, r9, cb0[1]
dp4 o0.z, r9, cb0[2]
dp4 o0.w, r9, cb0[3]
mul r1.yzw, r0.zww, -r0.zzw
mul r0.xy, r0.zw, cb0[5].zz
mul r0.xy, r2.xx, r0.xy
mul r1.yzw, r1.yzw, cb0[5].zzz
mul r1.xyz, r1.xxx, r1.yzw
mov r1.w, r0.x
add r5.yzw, r1.wyx, l(0, 0, 0, 1)
mov r0.zw, r1.yz
add r0.xyz, r0.wzy, l(1, 0, 0, 0)
mul r1.xyz, r2.yzz, -r2.yyz
mul r2.xy, r2.yz, cb0[6].zz
mul r2.xy, r4.xx, r2.xy
mul r1.xyz, r1.xyz, cb0[6].zzz
mul r1.xyz, r3.xxx, r1.xyz
mov r1.w, r2.x
add r5.yzw, r1.wyx, r5.yzw
mov r2.zw, r1.yz
add r0.xyz, r0.xyz, r2.wzy
mul r1.xyz, r3.yzz, -r3.yyz
mul r2.xy, r3.yz, cb0[7].zz
mul r2.xy, r6.xx, r2.xy
mul r1.xyz, r1.xyz, cb0[7].zzz
mul r1.xyz, r5.xxx, r1.xyz
mov r1.w, r2.x
add r3.xyz, r1.wyx, r5.yzw
mov r2.zw, r1.yz
add r0.xyz, r0.xyz, r2.wzy
mul r1.xyz, r4.yzz, -r4.yyz
mul r2.xy, r4.yz, cb0[8].zz
mul r2.xy, r8.xx, r2.xy
mul r1.xyz, r1.xyz, cb0[8].zzz
mul r1.xyz, r7.xxx, r1.xyz
mov r1.w, r2.x
add r3.xyz, r1.wyx, r3.xyz
mov r2.zw, r1.yz
add r0.xyz, r0.xyz, r2.wzy
mul r1.xyz, r3.xyz, r0.xyz
mad r0.xyz, r0.zxy, r3.yzx, -r1.xyz
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul o1.xyz, r0.www, r0.xyz
mov o2.xy, v1.xy
ret
