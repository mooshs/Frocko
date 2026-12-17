"""Render Frocko's project icon with the local PySide6 environment."""
from PySide6.QtCore import QSize
from PySide6.QtGui import QImage, QPainter
from PySide6.QtSvg import QSvgRenderer

icon = QSvgRenderer('chrome/frog.svg')
if not icon.isValid():
    raise ValueError('Missing frog artwork')
image = QImage(QSize(128,128), QImage.Format.Format_ARGB32)
image.fill(0)
painter = QPainter(image)
icon.render(painter)
painter.end()
if not image.save('frog.ico'):
    raise OSError('Could not write icon')
