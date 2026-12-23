float3 k;

float4 main(float3 texcoord : TEXCOORD) : COLOR
{
	return float4(reflect(texcoord, k) - texcoord.zxy * k.yzx + texcoord.yzx * k.zxy, 1);
}
