ps_3_0
def c11, -0.5, 0, 1, 0.100000001
def c12, 2, 3, 0, 0
dcl_texcoord v0.xy
dcl_texcoord1 v1.xyz
dcl_texcoord2 v2.xyz
dcl_texcoord3 v3.x
dcl_2d s0
texld r0, v0.xy, s0
add r1, r0.w, c11.x
texkill r1
add r1.xyz, c0.xyz, -v1.xyz
dp3 r1.w, r1.xyz, r1.xyz
rsq r2.x, r1.w
mov r2.yzw, c11.yzw
mad_sat r1.w, r1.w, -c0.w, r2.z
mul r1.xyz, r1.xyz, r2.xxx
nrm r3.xyz, v2.xyz
dp3_sat r1.x, r3.xyz, r1.xyz
mul r1.xyz, r1.xxx, c4.xyz
mad r1.xyz, r1.xyz, r1.www, c11.www
cmp r1.xyz, -c10.xxx, r2.www, r1.xyz
add r4.xyz, c1.xyz, -v1.xyz
dp3 r2.x, r4.xyz, r4.xyz
rsq r2.w, r2.x
mad_sat r2.x, r2.x, -c1.w, r2.z
mul r4.xyz, r2.www, r4.xyz
dp3_sat r2.w, r3.xyz, r4.xyz
mul r4.xyz, r2.www, c5.xyz
mad r4.xyz, r4.xyz, r2.xxx, r1.xyz
mov r4.w, c12.x
cmp r1.w, -c10.x, r2.y, r2.z
add r2.x, r1.w, -c10.x
cmp r1, r2.x, r1, r4
add r4.xyz, c2.xyz, -v1.xyz
dp3 r2.y, r4.xyz, r4.xyz
rsq r2.w, r2.y
mad_sat r2.y, r2.y, -c2.w, r2.z
mul r4.xyz, r2.www, r4.xyz
dp3_sat r2.w, r3.xyz, r4.xyz
mul r4.xyz, r2.www, c6.xyz
mad r4.xyz, r4.xyz, r2.yyy, r1.xyz
add r2.y, r1.w, -c10.x
cmp r2.y, r2.y, -c11.y, -c11.z
cmp r2.x, r2.x, -c11.y, r2.y
mov r4.w, c12.y
cmp r1, r2.x, r1, r4
add r4.xyz, c3.xyz, -v1.xyz
dp3 r2.y, r4.xyz, r4.xyz
rsq r2.w, r2.y
mad_sat r2.y, r2.y, -c3.w, r2.z
mul r4.xyz, r2.www, r4.xyz
dp3_sat r2.z, r3.xyz, r4.xyz
mul r3.xyz, r2.zzz, c7.xyz
mad r2.yzw, r3.xyz, r2.yyy, r1.xyz
add r1.w, r1.w, -c10.x
cmp r1.w, r1.w, -c11.y, r2.x
cmp r1.xyz, r1.www, r1.xyz, r2.yzw
mad r2.xyz, r0.xyz, -r1.xyz, c9.xyz
mul r0.xyz, r0.xyz, r1.xyz
mov oC0.w, r0.w
add r0.w, -c8.x, v3.x
mul_sat r0.w, r0.w, c8.y
mul r1.x, r0.w, c8.z
mad r1.xyz, r1.xxx, r2.xyz, r0.xyz
cmp oC0.xyz, -r0.www, r0.xyz, r1.xyz
