Texture2D color;
RWStructuredBuffer<uint> heads : register(u0);
RWStructuredBuffer<uint2> nodes : register(u1);
RWStructuredBuffer<uint> counter : register(u2);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int r1;
	int2 r2;
	r0.xy = sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r0.xyz = asint(color.Load(r0.xyz).xyw);
	r0.z = (asfloat(r0.z) < 0.00999999978) ? -1 : 0;
	if (r0.z != 0) {
		return;
	}
	InterlockedAdd(counter[0], 1, r1);
	r0.z = ((uint)r1.x >= 65536) ? -1 : 0;
	if (r0.z != 0) {
		return;
	}
	r0.z = sv_dispatchthreadid.y << 10;
	r2.x = r0.z + sv_dispatchthreadid.x;
	r2.y = 0;
	InterlockedExchange(heads[r2.x], r1.x, r2.x);
	r0.xy = f32tof16(asfloat(r0.xy));
	r2.y = r0.y * 65536 + r0.x;
	nodes[r1.x] = r2.xy;
}
