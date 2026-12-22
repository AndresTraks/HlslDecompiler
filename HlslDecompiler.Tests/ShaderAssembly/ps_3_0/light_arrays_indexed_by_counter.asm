ps_3_0
def c16, -4, -5, -6, -7
def c17, 0, 1, 2, 3
dcl_texcoord v0.xy
dcl_texcoord1 v1.xyz
dcl_texcoord2 v2.xyz
dcl_2d s0
nrm r0.xyz, v2.xyz
mov r1.xyz, c17.xxx
mov r0.w, c17.x
rep i0
add r2, r0.w, -c17
add r3, r0.w, c16
mov r4.x, c17.x
cmp r5, -r2_abs.x, c0, r4.x
cmp r5, -r2_abs.y, c1, r5
cmp r5, -r2_abs.z, c2, r5
cmp r5, -r2_abs.w, c3, r5
cmp r5, -r3_abs.x, c4, r5
cmp r5, -r3_abs.y, c5, r5
cmp r5, -r3_abs.z, c6, r5
cmp r5, -r3_abs.w, c7, r5
add r4.yzw, r5.xyz, -v1.xyz
dp3 r1.w, r4.yzw, r4.yzw
cmp r5.xyz, -r2_abs.xxx, c8.xyz, r4.xxx
cmp r5.xyz, -r2_abs.yyy, c9.xyz, r5.xyz
cmp r2.xyz, -r2_abs.zzz, c10.xyz, r5.xyz
cmp r2.xyz, -r2_abs.www, c11.xyz, r2.xyz
cmp r2.xyz, -r3_abs.xxx, c12.xyz, r2.xyz
cmp r2.xyz, -r3_abs.yyy, c13.xyz, r2.xyz
cmp r2.xyz, -r3_abs.zzz, c14.xyz, r2.xyz
cmp r2.xyz, -r3_abs.www, c15.xyz, r2.xyz
rsq r2.w, r1.w
mul r3.xyz, r2.www, r4.yzw
dp3_sat r2.w, r0.xyz, r3.xyz
mul r2.xyz, r2.www, r2.xyz
mad r1.w, r1.w, r5.w, c17.y
rcp r1.w, r1.w
mad r1.xyz, r2.xyz, r1.www, r1.xyz
add r0.w, r0.w, c17.y
endrep
texld r0, v0.xy, s0
mul oC0.xyz, r0.xyz, r1.xyz
mov oC0.w, c17.y
