cbuffer C : register(b0)
{
	uint count;
};

StructuredBuffer<float3> points : register(t0);
RWBuffer<float> output : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 r0;
	int4 r1;
	r0.xy = (float2)(uint2)sv_dispatchthreadid.xy;
	r0.z = 0;
	r0.w = 0;
	r1.x = 0;
	while (true) {
		r1.y = ((uint)r1.x >= count) ? -1 : 0;
		if (r1.y != 0) break;
		r1.yzw = asint(points[r1.x]);
		r1.yzw = asint(-(r0.xyz) + asfloat(r1.yzw));
		r1.y = asint(dot(asfloat(r1.yzw), asfloat(r1.yzw)));
		r1.y = asint(sqrt(asfloat(r1.y)));
		r0.w = r0.w + asfloat(r1.y);
		r1.x = r1.x + 1;
	}
	output[sv_dispatchthreadid.x] = r0.w;
}
