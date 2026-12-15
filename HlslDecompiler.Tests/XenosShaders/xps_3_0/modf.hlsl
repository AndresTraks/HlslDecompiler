float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	return 0.699999988 * fmod(1.42857146 * texcoord, 1) + texcoord;
}
