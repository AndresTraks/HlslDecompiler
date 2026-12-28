ps_3_0
def c1, 0.227026999, 0.121621601, 0.0540539995, 0.0162160005
def c2, 0, 1, 2, 0.194594607
def c3, 0, 3, 4, 0
dcl_texcoord v0.xy
dcl_2d s0
mov r0.xy, c0.xy
mad r1, r0.xyxy, c2.xyxz, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
mad r3, r0.xyxy, -c2.xyxz, v0.xyxy
texld r4, r3.xy, s0
texld r3, r3.zw, s0
add r1, r1, r3
add r2, r2, r4
mul r2, r2, c2.w
texld r3, v0.xy, s0
mad r2, r3, c1.x, r2
mad r1, r1, c1.y, r2
mad r2, r0.xyxy, c3.xyxz, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
mad r0, r0.xyxy, -c3.xyxz, v0.xyxy
texld r4, r0.xy, s0
texld r0, r0.zw, s0
add r0, r0, r2
add r2, r3, r4
mad r1, r2, c1.z, r1
mad oC0, r0, c1.w, r1
