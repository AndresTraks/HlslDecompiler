StructuredBuffer<uint> keys : register(t0);
RWStructuredBuffer<uint> buckets : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	r0.y = 0;
	r0.z = keys[sv_dispatchthreadid.x];
	r0.w = (uint)r0.z != 0 ? 31 - firstbithigh((uint)r0.z) : -1;
	r0.w = -(r0.w) + 31;
	r0.x = (r0.z != 0) ? r0.w : 0;
	InterlockedAdd(buckets[r0.x], 1);
	r0.x = asint((float)(uint)r0.x);
	r0.x = asint(asfloat(r0.x) * 0.03125);
	r0.y = countbits(r0.z);
	r0.z = firstbitlow(r0.z);
	r0.z = reversebits(r0.z);
	r0.y = asint((float)(uint)r0.y);
	r0.xy = f32tof16(asfloat(r0.xy));
	r0.x = r0.y * 65536 + r0.x;
	r0.x = r0.z ^ r0.x;
	r0.y = sv_dispatchthreadid.x + 64;
	buckets[r0.y] = r0.x;
}
