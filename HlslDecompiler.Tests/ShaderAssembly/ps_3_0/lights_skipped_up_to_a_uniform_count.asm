ps_3_0
def c17, -4, -5, -6, -7
def c18, 0, 1, 2, 3
dcl_texcoord v0.xy
dcl_texcoord1 v1.xyz
dcl_texcoord2 v2.xyz
dcl_2d s0
mov r0, c18.x
mov r1.x, c18.x
rep i0
break_ge r1.x, c16.x
add r2, r1.x, -c18
add r3, r1.x, c17
mov r4.x, c18.x
cmp r5, -r2_abs.x, c0, r4.x
cmp r5, -r2_abs.y, c1, r5
cmp r5, -r2_abs.z, c2, r5
cmp r2, -r2_abs.w, c3, r5
cmp r2, -r3_abs.x, c4, r2
cmp r2, -r3_abs.y, c5, r2
cmp r2, -r3_abs.z, c6, r2
cmp r2, -r3_abs.w, c7, r2
add r1.yzw, r2.xyz, -v2.xyz
dp3 r2.x, r1.yzw, r1.yzw
add r2.y, -r2.x, r2.w
add r2.z, r1.x, c18.y
cmp r2.y, r2.y, r1.x, r2.z
if_lt r2.w, r2.x
else
rsq r2.x, r2.x
mul r1.yzw, r1.yzw, r2.xxx
dp3 r1.y, v1.xyz, r1.yzw
add r1.z, r2.y, c18.y
cmp r2.y, -r1.y, r1.z, r2.y
if_ge -r1.y, c18.x
else
add r3, r2.y, -c18
add r5, r2.y, c17
cmp r4, -r3_abs.x, c8, r4.x
cmp r4, -r3_abs.y, c9, r4
cmp r4, -r3_abs.z, c10, r4
cmp r3, -r3_abs.w, c11, r4
cmp r3, -r5_abs.x, c12, r3
cmp r3, -r5_abs.y, c13, r3
cmp r3, -r5_abs.z, c14, r3
cmp r3, -r5_abs.w, c15, r3
mad r3, r3, r1.y, r0
if_lt -c17.x, r3.w
mov r0, r3
break_ne c18.y, -c18.y
endif
mov r0, r3
endif
endif
add r1.x, r2.y, c18.y
endrep
texld r1, v0.xy, s0
mul oC0, r0, r1
