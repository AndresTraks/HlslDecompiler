ps_3_0
def c9, 0, 1, 2, 3
def c10, 4, 5, 6, 7
def c11, -0.0000999999975, 10000, 0, 0
dcl_texcoord v0.xy
dcl_2d s0
add r0.xy, c0.xy, v0.xy
texld r0, r0.xy, s0
mul r1.x, r0.w, c0.z
mul r0, r0, r1.x
mov r2.xy, c9.xy
cmp r1.x, -c8.x, r2.x, r1.x
cmp r0, -c8.x, r2.x, r0
add r1.zw, c1.xy, v0.xy
texld r3, r1.zw, s0
mul r1.z, r3.w, c1.z
mad r4, r3, r1.z, r0
mad r3.x, c1.z, r3.w, r1.x
cmp r1.y, -c8.x, r2.x, r2.y
add r1.z, r1.y, -c8.x
cmp r0, r1.z, r0, r4
add r2.xy, c2.xy, v0.xy
texld r2, r2.xy, s0
mul r1.w, r2.w, c2.z
mad r4, r2, r1.w, r0
mov r3.yw, c9.zw
cmp r1.xy, r1.zz, r1.xy, r3.xy
add r1.w, r1.y, -c8.x
cmp r1.w, r1.w, -c9.x, -c9.y
cmp r1.z, r1.z, -c9.x, r1.w
cmp r0, r1.z, r0, r4
add r2.xy, c3.xy, v0.xy
texld r4, r2.xy, s0
mul r1.w, r4.w, c3.z
mad r5, r4, r1.w, r0
mad r3.z, c2.z, r2.w, r1.x
cmp r1.xy, r1.zz, r1.xy, r3.zw
add r1.w, r1.y, -c8.x
cmp r1.z, r1.w, -c9.x, r1.z
cmp r0, r1.z, r0, r5
add r2.xy, c4.xy, v0.xy
texld r2, r2.xy, s0
mul r1.w, r2.w, c4.z
mad r3, r2, r1.w, r0
mad r4.x, c3.z, r4.w, r1.x
mov r4.yw, c10.xy
cmp r1.xy, r1.zz, r1.xy, r4.xy
add r1.w, r1.y, -c8.x
cmp r1.z, r1.w, -c9.x, r1.z
cmp r0, r1.z, r0, r3
add r2.xy, c5.xy, v0.xy
texld r3, r2.xy, s0
mul r1.w, r3.w, c5.z
mad r5, r3, r1.w, r0
mad r4.z, c4.z, r2.w, r1.x
cmp r1.xy, r1.zz, r1.xy, r4.zw
add r1.w, r1.y, -c8.x
cmp r1.z, r1.w, -c9.x, r1.z
cmp r0, r1.z, r0, r5
add r2.xy, c6.xy, v0.xy
texld r2, r2.xy, s0
mul r1.w, r2.w, c6.z
mad r4, r2, r1.w, r0
mad r3.x, c5.z, r3.w, r1.x
mov r3.yw, c10.zw
cmp r1.xy, r1.zz, r1.xy, r3.xy
add r1.w, r1.y, -c8.x
cmp r1.z, r1.w, -c9.x, r1.z
cmp r0, r1.z, r0, r4
add r2.xy, c7.xy, v0.xy
texld r4, r2.xy, s0
mul r1.w, r4.w, c7.z
mad r5, r4, r1.w, r0
mad r3.z, c6.z, r2.w, r1.x
cmp r1.xy, r1.zz, r1.xy, r3.zw
add r1.y, r1.y, -c8.x
cmp r1.y, r1.y, -c9.x, r1.z
cmp r0, r1.y, r0, r5
mad r1.z, c7.z, r4.w, r1.x
cmp r1.x, r1.y, r1.x, r1.z
add r1.y, r1.x, c11.x
rcp r1.x, r1.x
cmp r1.x, r1.y, r1.x, c11.y
mul oC0, r0, r1.x
