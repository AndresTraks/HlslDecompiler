float4 main(float4 texcoord : TEXCOORD) : POSITION
{
	return float4(asin(texcoord.x), acos(texcoord.y), asin(texcoord.z), acos(texcoord.w));
}
