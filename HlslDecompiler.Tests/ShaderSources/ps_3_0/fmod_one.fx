float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	return fmod(1.42857146 * texcoord, 1);
}
