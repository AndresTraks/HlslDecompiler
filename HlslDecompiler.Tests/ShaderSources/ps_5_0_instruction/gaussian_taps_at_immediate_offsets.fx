SamplerState lin;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = tex.Sample(lin, texcoord.xy, int2(-1, 0));
	r0 = r0 * float4(0.239999995, 0.239999995, 0.239999995, 0.239999995);
	r1 = tex.Sample(lin, texcoord.xy, int2(-2, 0));
	r0 = r1 * float4(0.0599999987, 0.0599999987, 0.0599999987, 0.0599999987) + r0;
	r1 = tex.Sample(lin, texcoord.xy, int2(0, 0));
	r0 = r1 * float4(0.400000006, 0.400000006, 0.400000006, 0.400000006) + r0;
	r1 = tex.Sample(lin, texcoord.xy, int2(1, 0));
	r0 = r1 * float4(0.239999995, 0.239999995, 0.239999995, 0.239999995) + r0;
	r1 = tex.Sample(lin, texcoord.xy, int2(2, 0));
	o = r1 * float4(0.0599999987, 0.0599999987, 0.0599999987, 0.0599999987) + r0;

	return o;
}
