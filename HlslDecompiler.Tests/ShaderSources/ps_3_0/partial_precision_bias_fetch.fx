float4 tint;
sampler2D offsetMap;
sampler2D detail : register(s1);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	half3 t0 = tex2D(offsetMap, texcoord).xyw;
	return tex2Dbias(detail, half4(t0.xy, 0, t0.z)) * tint;
}
