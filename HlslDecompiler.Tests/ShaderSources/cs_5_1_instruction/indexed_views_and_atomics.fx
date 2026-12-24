cbuffer Pick : register(b0)
{
	uint t;
	uint s;
	uint b;
	uint c;
};

SamplerState samplers[4] : register(s0, space1);
Texture2D textures[8] : register(t0, space1);
ByteAddressBuffer raws[2] : register(t0, space2);
RWStructuredBuffer<float4> results[3] : register(u0, space1);
RWByteAddressBuffer counters[2] : register(u0, space2);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int2 r1;
	int2 r2;
	r0.x = t;
	uint2 dimensions0;
	textures[r0.x].GetDimensions(dimensions0.x, dimensions0.y);
	r0.xy = dimensions0.xy;
	r1.x = (uint)sv_dispatchthreadid.x / (uint)r0.x;
	r2.x = (uint)sv_dispatchthreadid.x % (uint)r0.x;
	r2.x = asint((float)(uint)r2.x);
	r2.y = asint((float)(uint)r1.x);
	r0.xy = asint((float2)(uint2)r0.xy);
	r0.xy = asint(asfloat(r2.xy) / asfloat(r0.xy));
	r0.z = t + 1;
	r0.w = s;
	r0 = asint(textures[r0.z].Gather(samplers[r0.w], asfloat(r0.xy)));
	r1.x = sv_dispatchthreadid.x << 2;
	r1.y = b;
	r1.x = raws[r1.y].Load(r1.x);
	r0 = asint(asfloat(r0) * asfloat(r1.x));
	r1.x = c;
	results[r1.x][sv_dispatchthreadid.x] = asfloat(r0);
	r0.x = c & 1;
	counters[r0.x].InterlockedAdd(0, 1);
}
