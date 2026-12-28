Texture2D normals;
RWTexture2D<uint> mask : register(u0);
RWStructuredBuffer<uint> flags : register(u1);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int2 r1;
	r0.xy = sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r0.xyz = asint(normals.Load(r0.xyz).xyz);
	r0.xyz = (float3(0.5, 0.5, 0.5) < asfloat(r0.xyz)) ? -1 : 0;
	r0.w = r0.x & 1;
	r0.x = (2 & ~1) | (r0.x & 1);
	r0.x = (r0.y != 0) ? r0.x : r0.w;
	r0.y = r0.x + 4;
	r0.x = (r0.z != 0) ? r0.y : r0.x;
	if (r0.x != 0) {
		r0.yz = (uint2)sv_dispatchthreadid.xy >> uint2(1, 1);
		r1 = (int2(0, 0) & ~(int2(1, 1) << int2(2, 3))) | ((sv_dispatchthreadid.xy << int2(2, 3)) & (int2(1, 1) << int2(2, 3)));
		r0.w = r1.y + r1.x;
		r0.w = r0.x << r0.w;
		InterlockedOr(mask[r0.yz], r0.w);
		InterlockedOr(flags[0], r0.x);
	}
	r0.x = ~r0.x;
	InterlockedAnd(flags[1], r0.x, r0.x);
	InterlockedXor(flags[2], r0.x);
}
