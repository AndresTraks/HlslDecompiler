float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	return sign(-texcoord) + texcoord;
}
