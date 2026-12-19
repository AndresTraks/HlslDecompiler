float4 shadowParameters;
sampler2D shadowMap;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = tex2Dproj(shadowMap, texcoord).x;
	return (texcoord.z / texcoord.w - (t0 + shadowParameters.x) >= 0 ? shadowParameters.yyyy : 1) * shadowParameters.z;
}
