cbuffer C : register(b0)
{
	uint count;
	float target;
};

StructuredBuffer<float> keys : register(t0);
RWStructuredBuffer<uint> result : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int2 r1;
	r0.x = asint((float)(uint)sv_dispatchthreadid.x);
	r0.x = asint(asfloat(r0.x) + target);
	r0.y = 0;
	r0.z = count;
	while (true) {
		r0.w = ((uint)r0.y >= (uint)r0.z) ? -1 : 0;
		if (r0.w != 0) break;
		r0.w = r0.z + r0.y;
		r0.w = (uint)r0.w >> 1;
		r1.x = asint(keys[r0.w]);
		r1.x = (asfloat(r1.x) < asfloat(r0.x)) ? -1 : 0;
		r1.y = r0.w + 1;
		r0.y = (r1.x != 0) ? r1.y : r0.y;
		r0.z = (r1.x != 0) ? r0.z : r0.w;
	}
	result[sv_dispatchthreadid.x] = r0.y;
}
