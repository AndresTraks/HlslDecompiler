cbuffer Pick : register(b0)
{
	uint layer;
	uint palette;
	uint target;
};

SamplerState samplers[2] : register(s3);
Texture2D cascades[4] : register(t1, space2);
StructuredBuffer<float4> palettes[3] : register(t0, space4);
RWTexture2D<float4> outputs[2] : register(u2, space1);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int4 r2;
	r0.xy = asint((float2)(uint2)sv_dispatchthreadid.xy);
	r0.xy = asint(asfloat(r0.xy) + float2(0.5, 0.5));
	r0.xy = asint(asfloat(r0.xy) * float2(0.001953125, 0.001953125));
	r0.z = layer & 1;
	r0.w = layer;
	r0 = asint(cascades[r0.w].SampleLevel(samplers[r0.z], asfloat(r0.xy), 0));
	r1.xy = sv_dispatchthreadid.xy;
	r1.zw = int2(0, 0);
	r2.x = sv_dispatchthreadid.z;
	r1 = asint(cascades[r2.x].Load(r1.xyz));
	r2.x = sv_dispatchthreadid.x & 15;
	r2.y = palette;
	r2 = asint(palettes[r2.y][r2.x]);
	r0 = asint(asfloat(r0) * asfloat(r2) + asfloat(r1));
	r1.x = target;
	outputs[r1.x][sv_dispatchthreadid.xy] = asfloat(r0);
}
