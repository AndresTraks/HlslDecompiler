float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	return float4(sin(-texcoord.x), sin(abs(texcoord.y)), cos(-abs(texcoord.z)), cos(texcoord.w));
}
