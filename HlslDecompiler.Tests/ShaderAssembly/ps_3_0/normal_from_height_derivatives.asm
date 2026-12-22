ps_3_0
def c1, 1, 0.5, 0, 0
dcl_texcoord v0.xy
dcl_2d s0
mov r0.z, c1.x
texld r1, v0.xy, s0
dsx r0.w, r1.x
dsy r1.x, r1.x
mul r0.y, -r1.x, c0.x
mul r0.x, -r0.w, c0.x
dp3 r0.z, r0.xyz, r0.xyz
rsq r1.z, r0.z
mul r1.xy, r0.xy, r1.zz
mad oC0.xyz, r1.xyz, c1.yyy, c1.yyy
mov oC0.w, c1.x
