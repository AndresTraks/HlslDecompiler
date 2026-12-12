ps_3_0
def c2, 1, 0, 0.5625, 0.75
def c3, 0.5, 0, 0, 0
dcl_texcoord v0.xyz
dcl_texcoord1 v1.xyz
dcl_cube s0
rcp r0.x, c1.x
mul r0.y, r0.x, r0.x
add r1.xyz, -c0.xyz, v0.xyz
nrm r2.xyz, r1.xyz
nrm r1.xyz, v1.xyz
dp3 r0.z, r2.xyz, r1.xyz
mad r0.w, r0.z, -r0.z, c2.x
mad r0.y, r0.y, -r0.w, c2.x
mad r0.w, r0.w, -c2.z, c2.x
rsq r0.w, r0.w
rcp r0.w, r0.w
mad r0.w, r0.z, c2.w, r0.w
mul r3.xyz, r1.xyz, r0.www
mad r3.xyz, r2.xyz, c2.www, -r3.xyz
texld r3, r3.xyz, s0
mul r3.xyz, r3.xyz, c3.xxx
cmp r0.w, r0.y, c2.x, c2.y
mul r0.xy, r0.ww, r0.xy
rsq r0.y, r0.y
rcp r0.y, r0.y
mad r0.y, r0.x, r0.z, r0.y
add r0.z, r0.z, r0.z
mad r4.xyz, r1.xyz, -r0.zzz, r2.xyz
texld r4, r4.xyz, s0
mul r0.yzw, r1.xyz, r0.yyy
dp3_sat r1.x, -r2.xyz, r1.xyz
mad r0.xyz, r0.xxx, r2.xyz, -r0.yzw
texld r0, r0.xyz, s0
mad r0.xyz, r0.xyz, c3.xxx, r3.xyz
add r0.w, -r1.x, c2.x
add r1.xyz, -r0.xyz, r4.xyz
mul r1.w, r0.w, r0.w
mul r1.w, r1.w, r1.w
mul r0.w, r0.w, r1.w
mad oC0.xyz, r0.www, r1.xyz, r0.xyz
mov oC0.w, c2.x
