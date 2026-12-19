float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	return exp(texcoord.x) + log(texcoord.y) + pow(texcoord, 2.5) + sqrt(texcoord.z) + frac(texcoord.w);
}
