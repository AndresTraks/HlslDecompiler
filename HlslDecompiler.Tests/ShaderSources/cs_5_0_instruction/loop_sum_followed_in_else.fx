StructuredBuffer<uint4> i : register(t0);
RWStructuredBuffer<uint4> o : register(u0);

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int4 r0;
	int4 r1;
	r0.x = sv_groupindex.x & 15;
	r0.x = ((uint)r0.x < 12) ? -1 : 0;
	if (r0.x != 0) {
		r0.x = i[sv_groupindex.x].x;
		r0.y = 4;
	} else {
		r0.xy = int2(0, 0);
		while (true) {
			r0.w = ((uint)r0.y >= 16) ? -1 : 0;
			if (r0.w != 0) break;
			r0.w = r0.y + sv_groupindex.x;
			r0.w = r0.w + 64;
			r1 = i[r0.w];
			r1.xy = r1.xy * r1.xy;
			r0.w = r1.y + r1.x;
			r0.w = r1.z * r1.z + r0.w;
			r0.w = r1.w * r1.w + r0.w;
			r0.x = r0.w + r0.x;
			r0.y = r0.y + 1;
		}
		r0.y = 6;
	}
	r0.z = 0;
	o[sv_groupindex.x] = r0.xyzz;
}
